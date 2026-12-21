using System.Windows.Controls;

namespace IskolarsSaanTayo.Views.Dashboard;

public partial class ProfileStatsView : UserControl
{
    public ProfileStatsView()
    {
        InitializeComponent();
    }

    public void SetReviewsCount(int count) => ReviewsCountLabel.Text = count.ToString();
    public void SetSavedPlacesCount(int count) => SavedPlacesCountLabel.Text = count.ToString();
    public void SetAccountType(string type) => AccountTypeLabel.Text = type;
}
