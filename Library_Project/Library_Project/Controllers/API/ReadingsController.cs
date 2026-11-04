using Library_Project.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library_Project.Controllers.API
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class ReadingsController : Controller
    {
        private readonly ILoanRepository _loanRepository;

        public ReadingsController(ILoanRepository loanRepository)
        {
            _loanRepository = loanRepository;
        }

        [HttpGet("{readerId}")]
        public async Task<IActionResult> GetReaderReadings(int readerId)
        {
            var loans = await _loanRepository.GetByReaderIdAsync(readerId);

            var readings = loans.Select(l => new Reading
            {
                LoanId = l.Id,
                BookTitle = l.Book.Title,
                LoanDate = l.LoanDate,
                ReturnDate = l.ReturnDate,
                Returned = l.Returned
            });

            return Ok(readings);
        }
    }
}