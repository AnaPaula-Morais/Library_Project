namespace Library_Project.Models
{
    public class AvailableReservationAlertViewModel
    {
        public int Reservation { get; set; }
        public string BookTitle { get; set; } = string.Empty;
        public DateTime? PickupDeadline { get; set; }
    }
}
