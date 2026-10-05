namespace Library_Project.Controllers.API
{
    public class Reading
    {
        public int LoanId { get; set; }
        public string BookTitle { get; set; }
        public DateTime LoanDate { get; set; }
        public int ReturnPeriod { get; set; }
        public bool Returned { get; set; }
    }
}
