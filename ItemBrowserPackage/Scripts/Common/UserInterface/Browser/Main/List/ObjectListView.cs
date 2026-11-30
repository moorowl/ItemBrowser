using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ItemBrowser.Common.Api;
using ItemBrowser.Common.Api.SortingAndFiltering;
using ItemBrowser.Common.Options;
using ItemBrowser.Common.Options.DiscoveredObjects;
using ItemBrowser.Utilities;
using ItemBrowser.Utilities.DataStructures;
using PugMod;
using UnityEngine;

namespace ItemBrowser.Common.UserInterface.Browser {
	public abstract class ObjectListView : MainSubView {
		private const float DynamicFiltersRefreshInterval = 1f;
		
		public VirtualObjectList objectList;
		public SearchBar searchInput;
		public ObjectListView[] otherListsToSyncSearchWith;
		public FiltersPanel filtersPanel;
		public CategoryFilterList primaryCategoryFilterList;
		public CategoryFilterList secondaryCategoryFilterList;
		public bool canHideUndiscoveredObjects;
		
		private bool _requestedListRefresh;
		private bool _requestedListRefreshPreservesScroll;
		private float _lastListRefreshFromDynamicFiltersTime;
		private Task<ListRefreshResults> _listRefreshTask;

		private List<ObjectDataCD> _filteredObjects = new();
		public IEnumerable<ObjectDataCD> FilteredObjects => _filteredObjects;
		public int IncludedObjects { get; private set; }
		public int ExcludedObjects { get; private set; }
		public int ExcludedObjectsFromFilters { get; private set; }
		
		private readonly Dictionary<Filter, FilterResults> _filterResults = new();
		private FilterResults _discoveredFilterResults;
		
		private string _lastSearchTerm = string.Empty;
		private bool _isSearchTermEmpty;
		private SearchResults _searchResults;
		private Task<SearchResults> _updateSearchResultsTask;
		public bool HighlightSearchResults { get; set; }

		private readonly List<Sorter> _sorters = new();
		private readonly List<SorterResults> _sorterResults = new();
		private int _currentSorterIndex;
		public bool UseReverseSorting { get; set; }
		public Sorter CurrentSorter => _currentSorterIndex < 0 || _currentSorterIndex >= _sorters.Count ? null : _sorters[_currentSorterIndex];
		
		private readonly List<CategoryFilter> _categoryFilters = new();
		private readonly List<CategoryFilterResults> _categoryFilterResults = new();
		private int _currentCategoryFilterIndex;
		public int? CurrentCategoryFilterPrimaryCategory { get; private set; }
		public int? CurrentCategoryFilterSecondaryCategory { get; private set; }
		public CategoryFilter CurrentCategoryFilter => _currentCategoryFilterIndex < 0 || _currentCategoryFilterIndex >= _categoryFilters.Count ? null : _categoryFilters[_currentCategoryFilterIndex];
		
		protected override void OnShow(bool isFirstTimeShowing) {
			base.OnShow(isFirstTimeShowing);
			
			if (isFirstTimeShowing) {
				SetupFiltersAndSorting();
				RequestListRefresh(false);
			} else {
				RequestListRefresh(true);
			}

			if (UpdateDiscoveredFilterResults())
				RequestListRefresh(true);
			
			UpdateListRefresh();

			OptionsManager.Instance.OnTagChanged += OnTagsChanged;
		}

		protected override void OnHide() {
			base.OnHide();

			OptionsManager.Instance.OnTagChanged -= OnTagsChanged;
		}

		private void SetupFiltersAndSorting() {
			_searchResults = SearchResults.Create("", GetIncludedObjects());

			// Setup sorters
			_currentSorterIndex = 0;
			_sorters.Clear();
			_sorters.AddRange(GetSorters());
			_sorterResults.Clear();
			UseReverseSorting = true;
			
			foreach (var sorter in _sorters)
				_sorterResults.Add(SorterResults.Create(sorter, GetIncludedObjects()));

			// Setup filters
			filtersPanel.Clear();

			var filterGroups = GetFilters().GroupBy(x => x.Group)
				.ToDictionary(group => group.Key, group => group.Select(x => x.Filter).ToList());

			foreach (var group in filterGroups) {
				filtersPanel.AddFilterGroup(group.Key, group.Value);

				foreach (var filter in group.Value)
					_filterResults[filter] = FilterResults.Create(filter, GetIncludedObjects());
			}
			
			// Setup category filters
			_currentCategoryFilterIndex = 0;
			CurrentCategoryFilterPrimaryCategory = null;
			CurrentCategoryFilterSecondaryCategory = null;
			_categoryFilters.Clear();
			_categoryFilters.AddRange(GetCategoryFilters());
			_categoryFilterResults.Clear();

			foreach (var categoryFilter in _categoryFilters)
				_categoryFilterResults.Add(CategoryFilterResults.Create(categoryFilter, GetIncludedObjects(), null, null));
			
			OnCategoryFilterStateChanged();
		}

		protected override void LateUpdate() {
			base.LateUpdate();

			UpdateSearchAndListRefresh();
			TryAutoSelectFirstSlot();
		}

		public void UpdateSearchAndListRefresh() {
			UpdateSearch(false);
			UpdateListRefresh();
		}
		
		private void OnTagsChanged(ObjectDataCD objectData, ObjectTagType tag, bool isAdded) {
			if (tag == ObjectTagType.Favorited || (tag == ObjectTagType.Discovered && UpdateDiscoveredFilterResults()))
				RequestListRefresh(true);
		}
		
		private bool UpdateDiscoveredFilterResults() {
			var updatedDiscoveryModeFilterResults = FilterResults.Create(new Filter(string.Empty) {
				Function = DiscoveredTracker.HasBeenDiscovered
			}, GetIncludedObjects());

			if (_discoveredFilterResults == null || !FilterResults.Equals(updatedDiscoveryModeFilterResults, _discoveredFilterResults)) {
				_discoveredFilterResults = updatedDiscoveryModeFilterResults;
				return true;
			}

			return false;
		}

		private bool UpdateDynamicFilterResults() {
			if (filtersPanel.ActiveDynamicFilters.Any() && Time.time >= _lastListRefreshFromDynamicFiltersTime + DynamicFiltersRefreshInterval) {
				var shouldRefresh = false;
				var includedObjects = GetIncludedObjects();

				foreach (var filter in filtersPanel.ActiveDynamicFilters) {
					var updatedFilterResults = FilterResults.Create(filter, includedObjects);

					if (!_filterResults.ContainsKey(filter) || !FilterResults.Equals(updatedFilterResults, _filterResults[filter])) {
						_filterResults[filter] = updatedFilterResults;
						shouldRefresh = true;
						// Debug.Log($"updating dynamic filter results for {filter.Name}");
					}
				}
				
				_lastListRefreshFromDynamicFiltersTime = Time.time;

				return shouldRefresh;
			}

			return false;
		}

		private void UpdateSearch(bool doNotSyncWithOtherLists) {
			var currentSearchTerm = searchInput.GetInputText();
			_isSearchTermEmpty = string.IsNullOrWhiteSpace(currentSearchTerm);
			if (currentSearchTerm == _lastSearchTerm)
				return;

			if (!doNotSyncWithOtherLists) {
				foreach (var otherList in otherListsToSyncSearchWith)
					otherList.SetSearchTermFromOtherList(currentSearchTerm);	
			}

			_searchResults = SearchResults.Create(currentSearchTerm, GetIncludedObjects());
			_lastSearchTerm = currentSearchTerm;
			
			RequestListRefresh(false);
		}

		public void SetSearchTermFromOtherList(string term) {
			searchInput.SetInputText(term);

			UpdateSearch(true);
		}

		private void TryAutoSelectFirstSlot() {
			if (Manager.ui.currentSelectedUIElement == null || Manager.ui.currentSelectedUIElement is BlockingUIElement || !SnapPoint.HasSnapPoint(Manager.ui.currentSelectedUIElement))
				objectList.TrySelectListItem(0);
		}
		
		public void OnFilterStateChanged(Filter filter) {
			if (filter == null)
				return;

			RequestListRefresh(false);
		}
		
		public void ToggleFiltersPanel() {
			filtersPanel.IsShowing = !filtersPanel.IsShowing;
			
			foreach (var otherList in otherListsToSyncSearchWith)
				otherList.filtersPanel.IsShowing = filtersPanel.IsShowing;
		}

		public void NextSort() {
			_currentSorterIndex++;
			if (_currentSorterIndex >= _sorters.Count)
				_currentSorterIndex = 0;

			RequestListRefresh(false);
		}
		
		public void PrevSort() {
			_currentSorterIndex--;
			if (_currentSorterIndex < 0)
				_currentSorterIndex = _sorters.Count - 1;

			RequestListRefresh(false);
		}

		public void CycleSortOrder() {
			UseReverseSorting = !UseReverseSorting;
			RequestListRefresh(false);
		}
		
		public void NextCategoryFilter() {
			_currentCategoryFilterIndex++;
			if (_currentCategoryFilterIndex >= _categoryFilters.Count)
				_currentCategoryFilterIndex = 0;
			
			CurrentCategoryFilterPrimaryCategory = CurrentCategoryFilter.ArePrimaryCategoriesRelevant ? null : 0;
			CurrentCategoryFilterSecondaryCategory = null;
			
			primaryCategoryFilterList?.scrollWindow.ResetScroll();
			secondaryCategoryFilterList?.scrollWindow.ResetScroll();
			
			OnCategoryFilterStateChanged();
		}
		
		public void PrevCategoryFilter() {
			_currentCategoryFilterIndex--;
			if (_currentCategoryFilterIndex < 0)
				_currentCategoryFilterIndex = _categoryFilters.Count - 1;
			
			CurrentCategoryFilterPrimaryCategory = CurrentCategoryFilter.ArePrimaryCategoriesRelevant ? null : 0;
			CurrentCategoryFilterSecondaryCategory = null;
			
			primaryCategoryFilterList?.scrollWindow.ResetScroll();
			secondaryCategoryFilterList?.scrollWindow.ResetScroll();
			
			OnCategoryFilterStateChanged();
		}

		public void TogglePrimaryCategoryFilter(int index) {
			CurrentCategoryFilterPrimaryCategory = CurrentCategoryFilterPrimaryCategory == index ? null : index;
            CurrentCategoryFilterSecondaryCategory = null;
            
            secondaryCategoryFilterList?.scrollWindow.ResetScroll();

            OnCategoryFilterStateChanged();
		}
		
		public void ToggleSecondaryCategoryFilter(int index) {
			CurrentCategoryFilterSecondaryCategory = CurrentCategoryFilterSecondaryCategory == index ? null : index;

			OnCategoryFilterStateChanged();
		}

		private void OnCategoryFilterStateChanged() {
			_categoryFilterResults[_currentCategoryFilterIndex] = CategoryFilterResults.Create(
				CurrentCategoryFilter,
				GetIncludedObjects(),
				CurrentCategoryFilterPrimaryCategory,
				CurrentCategoryFilterSecondaryCategory
			);

			if (primaryCategoryFilterList != null && secondaryCategoryFilterList != null) {
				var shouldPrimaryCategoryBeVisible = CurrentCategoryFilter.ArePrimaryCategoriesRelevant && CurrentCategoryFilter.PrimaryCategories.Count > 0;
				primaryCategoryFilterList.gameObject.SetActive(shouldPrimaryCategoryBeVisible);

				if (shouldPrimaryCategoryBeVisible)
					primaryCategoryFilterList.SetPrimaryCategories(CurrentCategoryFilter.PrimaryCategories);

				var shouldSecondaryCategoryBeVisible = shouldPrimaryCategoryBeVisible || (CurrentCategoryFilter.PrimaryCategories.Count > 0 && !CurrentCategoryFilter.ArePrimaryCategoriesRelevant);
				secondaryCategoryFilterList.gameObject.SetActive(shouldSecondaryCategoryBeVisible);

				if (shouldSecondaryCategoryBeVisible)
					secondaryCategoryFilterList.SetSecondaryCategories(CurrentCategoryFilterPrimaryCategory == null ? new List<CategoryFilter.SecondaryCategory>() : CurrentCategoryFilter.PrimaryCategories[CurrentCategoryFilterPrimaryCategory.Value].SecondaryCategories);
			}

			RequestListRefresh(false);
		}
		
		public void ClearSearch() {
			searchInput.ResetText();

			UpdateSearch(false);
			UpdateListRefresh();
		}

		public void RequestListRefresh(bool preserveScrollPosition) {
			_requestedListRefresh = true;
			if (!preserveScrollPosition)
				_requestedListRefreshPreservesScroll = false;
		}

		private void UpdateListRefresh() {
			if (_listRefreshTask is { IsCompleted: true }) {
				if (_listRefreshTask.IsCompletedSuccessfully) {
					var results = _listRefreshTask.Result;
					
					_filteredObjects = results.Objects;
					IncludedObjects = results.IncludedObjectsCount;
					ExcludedObjects = results.ExcludedObjectsCount;
					ExcludedObjectsFromFilters = results.ExcludedObjectsFromJustFiltersCount;

					objectList.SetEntries(_filteredObjects, results.ExcludedObjectsFromJustFiltersCount, results.PreserveScrollPosition);
				} else {
					Logger.LogException(_listRefreshTask.Exception);
					_requestedListRefresh = true;
				}
				
				_listRefreshTask = null;
			}

			if (IsShowing && _listRefreshTask == null && UpdateDynamicFilterResults())
				RequestListRefresh(true);
			
			if (_requestedListRefresh && _listRefreshTask == null && _currentSorterIndex < _sorterResults.Count && _currentCategoryFilterIndex < _categoryFilters.Count) {
				_listRefreshTask = RunListRefreshTask(_requestedListRefreshPreservesScroll);
				_requestedListRefreshPreservesScroll = true;
				_requestedListRefresh = false;
			}
		}
		
		private struct ListRefreshResults {
			public bool PreserveScrollPosition;
			public List<ObjectDataCD> Objects;
			public int IncludedObjectsCount;
			public int ExcludedObjectsCount;
			public int ExcludedObjectsFromJustFiltersCount;
		}
		
		private Task<ListRefreshResults> RunListRefreshTask(bool preserveScrollPosition) {
			return Task.Run(() => {
				var allObjects = GetIncludedObjects();

				var objectsFilteredByJustSearch = allObjects
					.Where(objectData => _isSearchTermEmpty || _searchResults.Matches(objectData))
					.ToList();

				var objectsSortedAndFullyFiltered = UseReverseSorting
					? allObjects
						.Where(objectData => (_isSearchTermEmpty || _searchResults.Matches(objectData)) && MatchesFilters(objectData))
						.OrderByDescending(objectData => OptionsManager.Instance.HasTag(objectData, ObjectTagType.Favorited) ? 1 : 0)
						.ThenByDescending(objectData => _sorterResults[_currentSorterIndex].GetScore(objectData))
						.ThenByDescending(objectData => _sorterResults[0].GetScore(objectData))
						.ToList()
					: allObjects
						.Where(objectData => (_isSearchTermEmpty || _searchResults.Matches(objectData)) && MatchesFilters(objectData))
						.OrderByDescending(objectData => OptionsManager.Instance.HasTag(objectData, ObjectTagType.Favorited) ? 1 : 0)
						.ThenBy(objectData => _sorterResults[_currentSorterIndex].GetScore(objectData))
						.ThenBy(objectData => _sorterResults[0].GetScore(objectData))
						.ToList();

				return new ListRefreshResults {
					PreserveScrollPosition = preserveScrollPosition,
					Objects = objectsSortedAndFullyFiltered,
					IncludedObjectsCount = objectsSortedAndFullyFiltered.Count,
					ExcludedObjectsCount = allObjects.Count - IncludedObjects,
					ExcludedObjectsFromJustFiltersCount = objectsFilteredByJustSearch.Count - objectsSortedAndFullyFiltered.Count,
				};
			});
		}

		private bool MatchesFilters(ObjectDataCD objectData) {
			return !(canHideUndiscoveredObjects && OptionsManager.Instance.DiscoveryMode && _isSearchTermEmpty && !_discoveredFilterResults.Matches(objectData))
			       && _categoryFilterResults[_currentCategoryFilterIndex].Matches(objectData)
			       && filtersPanel.FiltersToInclude.All(group => group.Any(filter => _filterResults[filter].Matches(objectData)))
			       && !filtersPanel.FiltersToExclude.Any(group => group.Any(filter => _filterResults[filter].Matches(objectData)));
		}
		
		public abstract List<Sorter> GetSorters();
		
		public abstract List<CategoryFilter> GetCategoryFilters();
		
		public abstract List<(string Group, Filter Filter)> GetFilters();
		
		public abstract HashSet<ObjectDataCD> GetIncludedObjects();
	}
}