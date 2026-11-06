using Library_Project.Data;
using Library_Project.Helpers;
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
        private readonly IUserHelper _userHelper;
        private readonly IReaderRepository _readerRepository;

        public ReadingsController(ILoanRepository loanRepository, IUserHelper userHelper,
            IReaderRepository readerRepository)
        {
            _loanRepository = loanRepository;
            _userHelper = userHelper;
            _readerRepository = readerRepository;
        }

        [HttpGet("{readerId}")]
        public async Task<IActionResult> GetReaderReadings(int readerId)
        {
            if (User.IsInRole("Reader"))
            {
                var currentUser = await _userHelper.GetUserByEmailAsync(User.Identity.Name);
                if(currentUser == null)
                {
                    return Unauthorized();
                }

                var reader = await _readerRepository.GetReaderByUserIdAsync(currentUser.Id);

                if(reader == null || reader.Id != readerId)
                {
                    return Forbid();
                }
            }
          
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