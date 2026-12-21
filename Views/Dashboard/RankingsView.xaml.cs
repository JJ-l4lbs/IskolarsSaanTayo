using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using IskolarsSaanTayo.Exceptions;
using IskolarsSaanTayo.Models;
using IskolarsSaanTayo.Services;
using IskolarsSaanTayo.Storage;
using IskolarsSaanTayo.Storage.Impl;

namespace IskolarsSaanTayo.Views.Dashboard;

public partial class RankingsView : UserControl
{
    private readonly IPlaceStorageService _placeStorage = new JsonPlaceStorageService();
    private readonly PlaceRatingService _ratingService = PlaceRatingService.Instance;
    private List<Place> _rankedPlaces = new();

    public RankingsView()
    {
        InitializeComponent();
        LoadRankingsState();
    }

    private void LoadRankingsState()
    {
        try
        {
            _rankedPlaces = _placeStorage.LoadAll()
                .Where(p => _ratingService.GetReviewCount(p.PlaceId) > 0)
                .OrderByDescending(p => _ratingService.GetAverageRating(p.PlaceId))
                .ToList();

            if (_rankedPlaces.Count == 0)
            {
                ShowEmptyState();
            }
            else
            {
                ShowRankedState();
                BindTopRanks();
                PopulateOtherRanks();
                UpdateStats();
            }
        }
        catch (StorageReadException)
        {
            ShowEmptyState();
        }
    }

    private void BindTopRanks()
    {
        if (_rankedPlaces.Count >= 1)
        {
            Place p = _rankedPlaces[0];
            FirstPlaceName.Text = p.Name;
            FirstPlaceCategory.Text = p.Category;
            FirstPlaceDescription.Text = p.Description;

            double avg = _ratingService.GetAverageRating(p.PlaceId);
            int reviews = _ratingService.GetReviewCount(p.PlaceId);

            FirstPlaceRating.Text = $"{avg:F1} {Stars(avg)}";
            FirstPlaceReviews.Text = reviews + (reviews == 1 ? " REVIEW" : " REVIEWS");
            FirstPlaceBox.Visibility = Visibility.Visible;
        }
        else
        {
            FirstPlaceBox.Visibility = Visibility.Collapsed;
        }

        if (_rankedPlaces.Count >= 2)
        {
            Place p = _rankedPlaces[1];
            SecondPlaceName.Text = p.Name;
            SecondPlaceCategory.Text = p.Category;
            SecondPlaceDescription.Text = p.Description;

            double avg = _ratingService.GetAverageRating(p.PlaceId);
            int reviews = _ratingService.GetReviewCount(p.PlaceId);

            SecondPlaceRating.Text = $"{avg:F1} {Stars(avg)}";
            SecondPlaceReviews.Text = reviews + (reviews == 1 ? " REVIEW" : " REVIEWS");
            SecondPlaceBox.Visibility = Visibility.Visible;
        }
        else
        {
            SecondPlaceBox.Visibility = Visibility.Collapsed;
        }
    }

    private void PopulateOtherRanks()
    {
        OtherRanksBox.Children.Clear();

        for (int i = 2; i < _rankedPlaces.Count; i++)
        {
            Place place = _rankedPlaces[i];
            int rank = i + 1;

            var item = new RankItemView
            {
                Margin = new Thickness(0, 0, 0, 14)
            };
            item.SetData(rank, place);
            OtherRanksBox.Children.Add(item);
        }
    }

    private void UpdateStats()
    {
        int totalRanked = _rankedPlaces.Count;
        int totalReviews = _rankedPlaces.Sum(p => _ratingService.GetReviewCount(p.PlaceId));
        double averageRating = _rankedPlaces.Count > 0
            ? _rankedPlaces.Average(p => _ratingService.GetAverageRating(p.PlaceId))
            : 0.0;

        TotalRankedLabel.Text = totalRanked.ToString();
        TotalReviewsLabel.Text = totalReviews.ToString();
        AverageRatingLabel.Text = $"{averageRating:F1}";
    }

    private void ShowEmptyState()
    {
        EmptyStateBox.Visibility = Visibility.Visible;
        RankedListBox.Visibility = Visibility.Collapsed;
        StatsBox.Visibility = Visibility.Collapsed;
    }

    private void ShowRankedState()
    {
        EmptyStateBox.Visibility = Visibility.Collapsed;
        RankedListBox.Visibility = Visibility.Visible;
        StatsBox.Visibility = Visibility.Visible;
    }

    private static string Stars(double rating)
    {
        int full = (int)rating;
        return new string('★', full) + new string('☆', 5 - full);
    }
}
