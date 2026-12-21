using System.Windows.Controls;
using IskolarsSaanTayo.Models;
using IskolarsSaanTayo.Services;

namespace IskolarsSaanTayo.Views.Dashboard;

public partial class RankItemView : UserControl
{
    private readonly PlaceRatingService _ratingService = PlaceRatingService.Instance;

    public RankItemView()
    {
        InitializeComponent();
    }

    public void SetData(int rank, Place place)
    {
        int reviews = _ratingService.GetReviewCount(place.PlaceId);
        double avg = _ratingService.GetAverageRating(place.PlaceId);

        RankLabel.Text = $"#{rank}";
        NameLabel.Text = place.Name;
        CategoryLabel.Text = place.Category;
        DescriptionLabel.Text = place.Description;

        int full = (int)avg;
        RatingLabel.Text = $"{avg:F1} {new string('★', full)}{new string('☆', 5 - full)}";
        ReviewsLabel.Text = $"{reviews} REVIEW{(reviews > 1 ? "S" : "")}";
    }
}
