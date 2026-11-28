
using Library_Project.Data;
using Library_Project.Data.Entities;
using Library_Project.Data.Enums;
using Library_Project.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Syncfusion.EJ2.Grids;

[Authorize(Roles = "Employee, Reader")]
public class ReservationsController : Controller
{
    private readonly IBookRepository _bookRepository;
    private readonly IUserHelper _userHelper;
    private readonly IReaderRepository _readerRepository;
    private readonly IReservationRepository _reservationRepository;
    private readonly ILoanRepository _loanRepository;

    public ReservationsController(IBookRepository bookRepository, IUserHelper userHelper,
        IReaderRepository readerRepository, IReservationRepository reservationRepository,
        ILoanRepository loanRepository)
    {
        _bookRepository = bookRepository;
        _userHelper = userHelper;
        _readerRepository = readerRepository;
        _reservationRepository = reservationRepository;
        _loanRepository = loanRepository;
    }

    // GET: RESERVATIONS
    public async Task<IActionResult> Index()
    {
        await _reservationRepository.ExpireOverdueReservationsAsync();

        var currentUser = await _userHelper.GetUserByEmailAsync(User.Identity.Name);

        var reservations = await _reservationRepository.GetAllWithDetailsAsync();
       
        if (User.IsInRole("Reader"))
        {
            var reader = currentUser != null
                ? await _readerRepository.GetReaderByUserIdAsync(currentUser.Id)
                : null;

            if (reader != null)
            {
                reservations = reservations.Where(r => r.ReaderId == reader.Id);

            }
            else
            {
                reservations = Enumerable.Empty<Reservation>();
            }
        }
        return View(reservations.ToList());
    }

    private async Task<bool> CanAccessReservationAsync(Reservation reservation)
    {
        if (reservation == null)
        {
            return false;
        }

        if (User.IsInRole("Employee"))
        {
            return true;
        }

        if (User.IsInRole("Reader"))
        {
            var currentUser = await _userHelper.GetUserByEmailAsync(User.Identity?.Name);
            if (currentUser == null)
            {
                return false;
            }

            var reader = await _readerRepository.GetReaderByUserIdAsync(currentUser.Id);
            return reader != null && reservation.ReaderId == reader.Id;
        }

        return false;
    }
    // GET: RESERVATIONS/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var reservation = await _reservationRepository.GetByIdWithDetailsAsync(id.Value);
        if (reservation == null)
        {
            return NotFound();
        }

        if(!await CanAccessReservationAsync(reservation))
        {
            return Forbid();
        }

        return View(reservation);
    }

    // GET: RESERVATIONS/Create
    public async Task<IActionResult> Create()
    {
        var user = await _userHelper.GetUserByEmailAsync(User.Identity.Name);
        if(user == null)
        { 
            return Challenge();
        }
        var unavailableBooks = _bookRepository.GetAllWithCategory()
            .Where(b => b.Stock <= 0);

        ViewBag.BookId = new SelectList(unavailableBooks, "Id", "Title");
        

        var reservation = new Reservation
        {
            ReservationDate = DateTime.Now,
            Status = ReservationStatus.Pending
        };

        if (User.IsInRole("Reader"))
        {
            var reader = await _readerRepository.GetReaderByUserIdAsync(user.Id);
            if (reader == null)
            {
                return NotFound();
            }

            reservation.ReaderId = reader.Id;
        }
        else
        {
            ViewBag.ReaderId = new SelectList(_readerRepository.GetComboBoxReaders());
        }
        return View(reservation);
    }

    // POST: RESERVATIONS/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Id,ReaderId,BookId,isReturned,ReservationDate")] Reservation reservation)
    {
        var currentUser = await _userHelper.GetUserByEmailAsync(User.Identity.Name);

        if(currentUser == null)
        {
            return Challenge();
        }

        if (User.IsInRole("Reader"))
        {
            var reader = await _readerRepository.GetReaderByUserIdAsync(currentUser.Id);
            if (reader == null)
            {
                return NotFound();
            }

            if(reader.Status != ReaderStatus.Approved)
            {
                ModelState.AddModelError(string.Empty, "Your account is still awaiting approval by an administrator, and you cannot make reservations.");
            }
            reservation.ReaderId = reader.Id; 
        }

        var book = await _bookRepository.GetByIdAsync(reservation.BookId);

        if (book == null)
        {
            return NotFound();
        }

        if (book.Stock > 0)
        {
            ModelState.AddModelError(string.Empty, "This book still has copies available for loan, so it cannot be reserved.");
        }

        bool hasReachedLimit = await _reservationRepository.HasUserReachedReservationLimitAsync(reservation.ReaderId);
        if (hasReachedLimit)
        {
            ModelState.AddModelError(string.Empty, "This reader has reached the maximum limit of active reservations.");
        }

        if (ModelState.IsValid)
        {
            reservation.ReservationDate = DateTime.Now;
            reservation.Status = ReservationStatus.Pending;

            await _reservationRepository.CreateAsync(reservation);
            return RedirectToAction(nameof(Index));
        }

        ViewBag.BookId = new SelectList(_bookRepository.GetAllWithCategory()
            .Where(b => b.Stock <= 0), "Id", "Title", reservation.BookId);

        if (!User.IsInRole("Reader"))
        {
            ViewBag.ReaderId = new SelectList(_readerRepository.GetComboBoxReaders());
        }

        return View(reservation);
    }

    // GET: RESERVATIONS/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var reservation = await _reservationRepository.getByIdAsync(id.Value);
        if (reservation == null)
        {
            return NotFound();
        }

        ViewBag.BookId = _bookRepository.GetComboBoxBooks(); ;
        ViewBag.ReaderId = _readerRepository.GetComboBoxReaders(); 
        return View(reservation);
    }

    // POST: RESERVATIONS/Edit/5
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int? id, [Bind("Id,Reader,ReaderId,Book,BookId,ReservationDate")] Reservation reservation)
    {
        if (id == null || id != reservation.Id)
        {
            return NotFound();
        }

        var existingReservation = await _reservationRepository.getByIdAsync(id.Value);
        if (existingReservation == null)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            existingReservation.ReaderId = reservation.ReaderId;
            existingReservation.BookId = reservation.BookId;
            existingReservation.ReservationDate = reservation.ReservationDate;

            try
            {
                await _reservationRepository.UpdateAsync(existingReservation);
                TempData["SuccessMessage"] = "Reservation updated successfully.";
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!await _reservationRepository.ExistsAsync(existingReservation.Id))
                {
                    return NotFound();
                }

                throw;
            }
        }

        ViewBag.BookId = _bookRepository.GetComboBoxBooks();
        ViewBag.ReaderId = _readerRepository.GetComboBoxReaders();
        return View(existingReservation);
    }

    // GET: RESERVATIONS/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var reservation = await _reservationRepository.GetByIdWithDetailsAsync(id.Value);
        if (reservation == null)
        {
            return NotFound();
        }

        return View(reservation);
    }

    // POST: RESERVATIONS/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int? id)
    {
        if(id == null)
        {
            return NotFound();
        }

        var reservation = await _reservationRepository.GetByIdWithDetailsAsync(id.Value);
        if (reservation != null)
        {
            await _reservationRepository.DeleteAsync(reservation);
        }

        return RedirectToAction(nameof(Index));
    }

    //Indica que esta ação só responde a requisições HTTP post, evitando que cancelamentos aconteçam 
    //por simples acessos via link
    [HttpPost]
    //Projege contra ataques exiginfo um token antifalsificação válido enviado pelo forms
    [ValidateAntiForgeryToken]
    ///método assincrono que recebe um Id da reserva a cancelar, e retorna uma resultado HTTP
    public async Task<IActionResult> Cancel(int id)
    {
        //Busca o utilizador autenticado atual, se não encontrar retorna Challenge, redirecionando para o login
        var currentUser = await _userHelper.GetUserByEmailAsync(User.Identity.Name);
        if(currentUser== null)
        {
            return Challenge();
        }

        //verifica se o utilizador pertence aos perfis admin e Employee
        bool isStaff = User.IsInRole("Admin") || User.IsInRole("Employee");
        int? readerId = null;

        //Se não for staff, procura o registo do Reader associado a current.Id.
        //Se nao existir retorna not found, caso exista, guarda reader.Id para que o repositório
        //possa validar se a reserva pertence mesmo ao leitor,
        if (!isStaff)
        {
            var reader = await _readerRepository.GetReaderByUserIdAsync(currentUser.Id);
            if(reader == null)
            {
                return NotFound();
            }
            readerId = reader.Id;
        }

        //carrega a reserva com detalhes antes de canceler
        var reservationBeforeCancel = await _reservationRepository.GetByIdWithDetailsAsync(id);
        //Executa a lógica de cancelamento no repositório/banco de dados, levando
        //em conta se é staff ou leitor
        bool cancelled = await _reservationRepository.CancelreservationAsync(id, readerId, isStaff);

        if (!cancelled)
        {
            TempData["ErrorMessage"] = "Unable to cancel this reservation";
            return RedirectToAction(nameof(Index));
        }

        TempData["SuccessMessage"] = "Reservation cancelled successfully";

        //Se a reserva existia e estava com o estado Disponível, chama NotifyNextPendingReservationAsync
        //para avisar a próxima reserva pendente.
        if (reservationBeforeCancel != null && reservationBeforeCancel.Status == ReservationStatus.Available)
        {
            await _reservationRepository.NotifyNextPendingReservationAsync(
            reservationBeforeCancel.BookId);
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = "Admin, Employee")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Fulfill(int id)
    {
        var reservation = await _reservationRepository.GetByIdWithDetailsAsync(id);
        if (reservation == null)
        {
            return NotFound();
        }

        //So permite atender reservas que estjam marcadas como disponíveis
        if (reservation.Status != ReservationStatus.Available)
        {
            TempData["ErrorMessage"] = "Only reservations with Available status can be fulfilled.";
            return RedirectToAction(nameof(Index));
        }

        //Se houver data limite de levantamento e a hora atual já estiver ultrapassado este prazo
        //Atualiza o estado da reserva para Expirado e grava via UpdateAsync
        //Chama o NotifyNextPendingReservationAsync para notificar o proximo leitor da fila
        if (reservation.PickupDeadline.HasValue && DateTime.Now > reservation.PickupDeadline.Value)
        {
            reservation.Status = ReservationStatus.Expired;
            await _reservationRepository.UpdateAsync(reservation);
            await _reservationRepository.NotifyNextPendingReservationAsync(reservation.BookId);

            TempData["ErrorMessage"] = "The pickup deadline has expired. The reservation was marked as Expired and the next reader in line was notified.";
            return RedirectToAction(nameof(Index));
        }

        //Bloquei o empréstimo se o leitor tiver multas por pagar ou enprestimos em atraso
        if (await _loanRepository.HasUnpaidFeesAsync(reservation.ReaderId) ||
            await _loanRepository.HasUserOverdueLoansAsync(reservation.ReaderId))
        {
            TempData["ErrorMessage"] = "This reader cannot borrow books due to unpaid fines or overdue loans.";
            return RedirectToAction(nameof(Index));
        }

        //tenta criar o egisto de Loan e atualizar o stock
        var loan = new Loan
        {
            BookId = reservation.BookId,
            ReaderId = reservation.ReaderId
        };

        bool loanCreated = await _loanRepository.CreateLoanWithStockUpdateAsync(loan);
        if (!loanCreated)
        {
            TempData["ErrorMessage"] = "Could not create the loan. Check book stock or the reader's active loan limit.";
            return RedirectToAction(nameof(Index));
        }

        //marca a reserva como completa, guarda na base de dados, define mensagem
        //de sucesso e redireciona para o index
        reservation.Status = ReservationStatus.Fulfilled;
        await _reservationRepository.UpdateAsync(reservation);

        TempData["SuccessMessage"] = "Reservation fulfilled and loan created successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = "Admin, Employee")]
    [ValidateAntiForgeryToken]
    //Simula a expiração de uma reserva de forma imediata, para demostrar sem esperar
    public async Task<IActionResult> ForceExpire(int id)
    {
        var reservation = await _reservationRepository.GetByIdWithDetailsAsync(id);
        if (reservation == null)
        {
            return NotFound();
        }

        //Se a reserva estava pendente passa a disponível antes de forçar a expiração
        if (reservation.Status == ReservationStatus.Pending)
        {
            reservation.Status = ReservationStatus.Available;
        }

        //Define PickupDeadLine(prazo para retirada) para 1 minuto atás e guarda com Update
        reservation.PickupDeadline = DateTime.Now.AddMinutes(-1);
        await _reservationRepository.UpdateAsync(reservation);

        //Chama ExpireOverdueReservationsAsync, que deve localizar reservas vencidas
        //marca-la como Expiradas e notificar proxima reserva pendente
        await _reservationRepository.ExpireOverdueReservationsAsync();

        TempData["SuccessMessage"] = "Reservation expired and next reader in queue notified.";
        return RedirectToAction(nameof(Index));
    }
    private async Task<bool> ReservationExists(int id)
    {
        return await _reservationRepository.ExistsAsync(id);
    }
}
