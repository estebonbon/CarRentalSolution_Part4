
using CarRental.CustomControllers;
using CarRental.Data;
using CarRental.Models;
using CarRental.Utilities;
using CarRental.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

public class ReservationController : ElephantController
{
    private readonly CarRentalContext _context;

    public ReservationController(CarRentalContext context)
    {
        _context = context;
    }

    // GET: RESERVATION
    [Authorize(Roles = "Admin, Staff, Supervisor")]
    public async Task<IActionResult> Index(string? SearchString, int? LocationID, Status? StatusFilter, int? EmployeeID,
        string? actionButton, int? page, int? pageSizeID, string sortDirection = "asc", string sortField = "Pickup")
    {
        //List of sort options.
        //NOTE: make sure this array has matching values to the column headings
        string[] sortOptions = new[] { "Reservation #", "Pickup", "Return", "Pickup Location", "Status" };

        //Count the number of filters applied - start by assuming no filters
        ViewData["Filtering"] = "btn-outline-secondary";
        int numberFilters = 0;
        //Then in each "test" for filtering, add to the count of Filters applied

        PopulateFilterDropDownLists(StatusFilter);    //Data for Pickup Location, Status and Employee Filter DDL

        //Start with Includes but make sure your expression returns an
        //IQueryable<Reservation> so we can add filter and sort options later.
        var reservations = _context.Reservations
            .Include(r => r.Employee)
            .Include(r => r.Location)
            .Include(r => r.CustomerReservations
                .OrderBy(cr => cr.Customer.LastName)
                    .ThenBy(cr => cr.Customer.FirstName))
                .ThenInclude(cr => cr.Customer)
            .AsNoTracking();

        //Add as many filters as needed
        if (LocationID.HasValue)
        {
            reservations = reservations.Where(r => r.LocationID == LocationID);
            numberFilters++;
        }
        if (StatusFilter.HasValue)
        {
            reservations = reservations.Where(r => r.Status == StatusFilter);
            numberFilters++;
        }
        if (EmployeeID.HasValue)
        {
            reservations = reservations.Where(r => r.EmployeeID == EmployeeID);
            numberFilters++;
        }
        if (!String.IsNullOrEmpty(SearchString))
        {
            reservations = reservations.Where(r => r.ReservationNumber.ToUpper().Contains(SearchString.ToUpper())
                                   || r.CustomerReservations.Any(cr => cr.Customer.LastName.ToUpper().Contains(SearchString.ToUpper())
                                        || cr.Customer.FirstName.ToUpper().Contains(SearchString.ToUpper())));
            numberFilters++;
        }

        //Give feedback about the state of the filters
        if (numberFilters != 0)
        {
            //Toggle the Open/Closed state of the collapse depending on if we are filtering
            ViewData["Filtering"] = " btn-danger";
            //Show how many filters have been applied
            ViewData["numberFilters"] = "(" + numberFilters.ToString()
                + " Filter" + (numberFilters > 1 ? "s" : "") + " Applied)";
            //Keep the Bootstrap collapse open
            ViewData["ShowFilter"] = " show";
        }

        //Before we sort, see if we have called for a change of filtering or sorting
        if (!String.IsNullOrEmpty(actionButton)) //Form Submitted!
        {
            page = 1;//Reset page to start

            if (sortOptions.Contains(actionButton))//Change of sort is requested
            {
                if (actionButton == sortField) //Reverse order on same field
                {
                    sortDirection = sortDirection == "asc" ? "desc" : "asc";
                }
                sortField = actionButton;//Sort by the button clicked
            }
        }
        if (sortField == "Reservation #")
        {
            if (sortDirection == "asc")
            {
                reservations = reservations
                    .OrderBy(r => r.ReservationNumber);
            }
            else
            {
                reservations = reservations
                    .OrderByDescending(r => r.ReservationNumber);
            }
        }
        else if (sortField == "Return")
        {
            if (sortDirection == "asc")
            {
                reservations = reservations
                    .OrderBy(r => r.ReturnDate)
                    .ThenBy(r => r.ReservationNumber);
            }
            else
            {
                reservations = reservations
                    .OrderByDescending(r => r.ReturnDate)
                    .ThenBy(r => r.ReservationNumber);
            }
        }
        else if (sortField == "Pickup Location")
        {
            if (sortDirection == "asc")
            {
                reservations = reservations
                    .OrderBy(r => r.Location.Name)
                    .ThenBy(r => r.PickupDate);
            }
            else
            {
                reservations = reservations
                    .OrderByDescending(r => r.Location.Name)
                    .ThenBy(r => r.PickupDate);
            }
        }
        else if (sortField == "Status")
        {
            if (sortDirection == "asc")
            {
                reservations = reservations
                    .OrderBy(r => r.Status)
                    .ThenBy(r => r.PickupDate);
            }
            else
            {
                reservations = reservations
                    .OrderByDescending(r => r.Status)
                    .ThenBy(r => r.PickupDate);
            }
        }
        else //Sorting by Pickup Date
        {
            if (sortDirection == "asc")
            {
                reservations = reservations
                    .OrderBy(r => r.PickupDate)
                    .ThenBy(r => r.ReservationNumber);
            }
            else
            {
                reservations = reservations
                    .OrderByDescending(r => r.PickupDate)
                    .ThenBy(r => r.ReservationNumber);
            }
        }

        //Set sort for next time
        ViewData["sortField"] = sortField;
        ViewData["sortDirection"] = sortDirection;

        //Handle Paging
        int pageSize = PageSizeHelper.SetPageSize(HttpContext, pageSizeID, ControllerName());
        ViewData["pageSizeID"] = PageSizeHelper.PageSizeList(pageSize);
        var pagedData = await PaginatedList<Reservation>.CreateAsync(reservations.AsNoTracking(), page ?? 1, pageSize);

        return View(pagedData);
    }

    // GET: RESERVATION/Details/5
    [Authorize(Roles = "Admin, Staff, Supervispr")]
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var reservation = await _context.Reservations
            .Include(r => r.Employee)
            .Include(r => r.Location)
            .Include(r => r.CustomerReservations
                .OrderBy(cr => cr.Customer.LastName)
                    .ThenBy(cr => cr.Customer.FirstName))
                .ThenInclude(cr => cr.Customer)
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.ID == id);

        if (reservation == null)
        {
            return NotFound();
        }

        return View(reservation);
    }

    // GET: RESERVATION/Create
    [Authorize(Roles = "Admin, Staff, Supervisor")]
    public async Task<IActionResult> Create()
    {
        //Start with default dates so the date inputs are not blank (0001-01-01)
        Reservation reservation = new Reservation
        {
            ReservationNumber = "CR-" + Random.Shared.Next(10000, 100000),
            PickupDate = DateTime.Today.AddDays(1).AddHours(9),
            ReturnDate = DateTime.Today.AddDays(2).AddHours(9)
        };
        await PopulateAssignedCustomerDataAsync(reservation);
        PopulateDropDownLists();
        return View(reservation);
    }

    // POST: RESERVATION/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin, Staff, Supervisor")]
    public async Task<IActionResult> Create([Bind("ID,ReservationNumber,PickupDate,ReturnDate,Status,EmployeeID,LocationID")] Reservation reservation, string[] selectedOptions)
    {
        try
        {
            //Add the selected Customers
            await UpdateReservationCustomersAsync(selectedOptions, reservation);

            if (ModelState.IsValid)
            {
                _context.Add(reservation);
                await _context.SaveChangesAsync();
                var returnUrl = ViewData["returnURL"]?.ToString();
                if (string.IsNullOrEmpty(returnUrl))
                {
                    return RedirectToAction(nameof(Index));
                }
                return Redirect(returnUrl);
            }
        }
        catch (RetryLimitExceededException /* dex */)//This is a Transaction in the Database!
        {
            ModelState.AddModelError("", "Unable to save changes after multiple attempts. " +
                "Try again, and if the problem persists, see your system administrator.");
        }
        catch (DbUpdateException dex)
        {
            if (dex.GetBaseException().Message.Contains("UNIQUE constraint failed: Reservations.ReservationNumber"))
            {
                ModelState.AddModelError("ReservationNumber", "Unable to save changes. Remember, you cannot have duplicate Reservation numbers.");
            }
            else
            {
                ModelState.AddModelError("", "Unable to save changes. Try again, and if the problem persists see your system administrator.");
            }
        }

        //Validation Error so give the user another chance.
        await PopulateAssignedCustomerDataAsync(reservation);
        PopulateDropDownLists(reservation);
        return View(reservation);
    }

    // GET: RESERVATION/Edit/5
    [Authorize(Roles = "Admin, Staff, Supervisor")]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var reservation = await _context.Reservations
            .Include(r => r.CustomerReservations
                .OrderBy(cr => cr.Customer.LastName)
                    .ThenBy(cr => cr.Customer.FirstName))
                .ThenInclude(cr => cr.Customer)
            .FirstOrDefaultAsync(m => m.ID == id);

        if (reservation == null)
        {
            return NotFound();
        }

        await PopulateAssignedCustomerDataAsync(reservation);
        PopulateDropDownLists(reservation);
        return View(reservation);
    }

    // POST: RESERVATION/Edit/5
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin, Staff, Supervisor")]
    public async Task<IActionResult> Edit(int id, string[] selectedOptions)
    {
        //Go get the reservation to update
        var reservationToUpdate = await _context.Reservations
            .Include(r => r.CustomerReservations
                .OrderBy(cr => cr.Customer.LastName)
                    .ThenBy(cr => cr.Customer.FirstName))
                .ThenInclude(cr => cr.Customer)
            .FirstOrDefaultAsync(m => m.ID == id);

        //Check that you got it or exit with a not found error
        if (reservationToUpdate == null)
        {
            return NotFound();
        }

        //Update the Customers on the Reservation
        await UpdateReservationCustomersAsync(selectedOptions, reservationToUpdate);

        //Try updating it with the values posted
        if (await TryUpdateModelAsync<Reservation>(reservationToUpdate, "",
            r => r.PickupDate, r => r.ReturnDate,
            r => r.Status, r => r.EmployeeID, r => r.LocationID))
        {
            try
            {
                await _context.SaveChangesAsync();
                var returnUrl = ViewData["returnURL"]?.ToString();
                if (string.IsNullOrEmpty(returnUrl))
                {
                    return RedirectToAction(nameof(Index));
                }
                return Redirect(returnUrl);
            }
            catch (RetryLimitExceededException /* dex */)
            {
                ModelState.AddModelError("", "Unable to save changes after multiple attempts. " +
                    "Try again, and if the problem persists, see your system administrator.");
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!ReservationExists(reservationToUpdate.ID))
                {
                    ModelState.AddModelError("", "Unable to save changes. The Reservation was deleted by another user.");
                }
                else
                {
                    ModelState.AddModelError("", "Unable to save changes. The Reservation was changed by another user. " +
                        "Go back to the list and try again.");
                }
            }
            catch (DbUpdateException dex)
            {
                if (dex.GetBaseException().Message.Contains("UNIQUE constraint failed: Reservations.ReservationNumber"))
                {
                    ModelState.AddModelError("ReservationNumber", "Unable to save changes. Remember, you cannot have duplicate Reservation numbers.");
                }
                else
                {
                    ModelState.AddModelError("", "Unable to save changes. Try again, and if the problem persists see your system administrator.");
                }
            }
        }

        //Validation Error so give the user another chance.
        await PopulateAssignedCustomerDataAsync(reservationToUpdate);
        PopulateDropDownLists(reservationToUpdate);
        return View(reservationToUpdate);
    }

    // GET: RESERVATION/Delete/5
    [Authorize(Roles = "Admin, Supervisor")]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var reservation = await _context.Reservations
            .Include(r => r.Employee)
            .Include(r => r.Location)
            .Include(r => r.CustomerReservations.OrderBy(cr => cr.Customer.LastName).ThenBy(cr => cr.Customer.FirstName))
                .ThenInclude(cr => cr.Customer)
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.ID == id);

        if (reservation == null)
        {
            return NotFound();
        }

        //Added for 4b
        if (User.IsInRole("Supervisor") && !User.IsInRole("Admin") && reservation.CreatedBy != User.Identity?.Name ) //2
        {
            ModelState.AddModelError("", "As a Supervisor, you cannot delete this Reservation " +
                "because you did not enter it into the system.");


            ViewData["NoSubmit"] = "disabled=disabled";
            return View(reservation);
        }
        return View(reservation);
    }

    // POST: RESERVATION/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin, Supervisor")]
    public async Task<IActionResult> DeleteConfirmed(int? id)
    {
        var reservation = await _context.Reservations
             .Include(r => r.Employee)
             .Include(r => r.Location)
             .Include(r => r.CustomerReservations.OrderBy(cr => cr.Customer.LastName).ThenBy(cr => cr.Customer.FirstName))
                .ThenInclude(cr => cr.Customer)
                      .FirstOrDefaultAsync(m => m.ID == id);

        if (reservation == null)
        {
            return NotFound();
        }

        //Added for 4b
        if (User.IsInRole("Supervisor") && !User.IsInRole("Admin") && reservation.CreatedBy != User.Identity?.Name) //2
        {
            ModelState.AddModelError("", "As a Supervisor, you cannot delete this Reservation " +
                "because you did not enter it into the system.");


            ViewData["NoSubmit"] = "disabled=disabled";
            return View(reservation);
        }

        try
        {
            //Note: Cascade Delete removes the Reservation's CustomerReservation records
            _context.Reservations.Remove(reservation);
            await _context.SaveChangesAsync();
            var returnUrl = ViewData["returnURL"]?.ToString();
            if (string.IsNullOrEmpty(returnUrl))
            {
                return RedirectToAction(nameof(Index));
            }
            return Redirect(returnUrl);
        }
        catch (DbUpdateException)
        {
            //Note: there is really no reason a delete should fail if you can "talk" to the database.
            ModelState.AddModelError("", "Unable to delete record. Try again, and if the problem persists see your system administrator.");
        }
        return View(reservation);
    }

    // Populates the Employee and Location dropdowns and selects the reservation's current values when editing.
    private void PopulateDropDownLists(Reservation? reservation = null)
    {
        ViewData["EmployeeID"] = EmployeeSelectList(reservation?.EmployeeID);
        ViewData["LocationID"] = LocationSelectList(reservation?.LocationID);
    }

    // Populates the Pickup Location, Status and Employee dropdowns used to filter the Index.
    private void PopulateFilterDropDownLists(Status? selectedStatus = null)
    {
        ViewData["LocationID"] = LocationSelectList(null);

        ViewData["StatusFilter"] = new SelectList(Enum.GetValues(typeof(Status)), selectedStatus);

        //Show all Employees (Active and Inactive) so older Reservations can still be found
        ViewData["EmployeeID"] = new SelectList(_context.Employees
            .OrderBy(e => e.LastName)
            .ThenBy(e => e.FirstName), "ID", "Summary");
    }

    //Create methods that return each SelectList separately
    //and one method to put them all into ViewData.
    private SelectList EmployeeSelectList(int? selectedId)
    {
        //BONUS: only Active Employees can be assigned, but keep the current Employee
        //in the list when editing an older Reservation
        return new SelectList(_context.Employees
            .Where(e => e.IsActive || e.ID == selectedId)
            .OrderBy(e => e.LastName)
            .ThenBy(e => e.FirstName), "ID", "Summary", selectedId);
    }

    private SelectList LocationSelectList(int? selectedId)
    {
        return new SelectList(_context.Locations
            .OrderBy(l => l.Name), "ID", "Name", selectedId);
    }

    /// <summary>
    /// Prepares the two MultiSelectLists for the listboxes:
    /// Customers already on the Reservation (Selected) and all other Customers (Available).
    /// Customers are shown by full name, sorted by last name, then first name.
    /// </summary>
    /// <param name="reservation">The Reservation entity with included CustomerReservations</param>
    private async Task PopulateAssignedCustomerDataAsync(Reservation reservation)
    {
        var allCustomers = await _context.Customers
            .OrderBy(c => c.LastName)
            .ThenBy(c => c.FirstName)
            .ToListAsync();

        var assignedCustomerIds = new HashSet<int>(
            reservation.CustomerReservations?.Select(cr => cr.CustomerID) ?? Enumerable.Empty<int>()
        );

        var selected = new List<ListOptionVM>();
        var available = new List<ListOptionVM>();

        foreach (var customer in allCustomers)
        {
            var option = new ListOptionVM
            {
                ID = customer.ID,
                DisplayText = customer.Summary
            };

            if (assignedCustomerIds.Contains(customer.ID))
            {
                selected.Add(option);
            }
            else
            {
                available.Add(option);
            }
        }

        ViewData["selOpts"] = new MultiSelectList(selected, "ID", "DisplayText");
        ViewData["availOpts"] = new MultiSelectList(available, "ID", "DisplayText");
    }

    /// <summary>
    /// Updates the CustomerReservations for a Reservation to match the Selected listbox.
    /// </summary>
    /// <param name="selectedOptions">IDs of the selected Customers</param>
    /// <param name="reservationToUpdate">The Reservation entity to update</param>
    private async Task UpdateReservationCustomersAsync(string[] selectedOptions, Reservation reservationToUpdate)
    {
        if (selectedOptions == null || selectedOptions.Length == 0)
        {
            //A Reservation must include at least one Customer
            ModelState.AddModelError("", "You must select at least one Customer for the Reservation.");
            return;
        }

        var selectedIds = selectedOptions.Select(int.Parse).ToHashSet();
        var currentIds = reservationToUpdate.CustomerReservations.Select(cr => cr.CustomerID).ToHashSet();

        var allCustomers = await _context.Customers.ToListAsync();

        foreach (var customer in allCustomers)
        {
            var customerId = customer.ID;
            var isSelected = selectedIds.Contains(customerId);
            var isCurrentlyAssigned = currentIds.Contains(customerId);

            if (isSelected && !isCurrentlyAssigned)
            {
                reservationToUpdate.CustomerReservations.Add(new CustomerReservation
                {
                    CustomerID = customerId,
                    ReservationID = reservationToUpdate.ID
                });
            }

            if (!isSelected && isCurrentlyAssigned)
            {
                var reservationToRemove = reservationToUpdate.CustomerReservations.FirstOrDefault(cr => cr.CustomerID == customerId);

                if (reservationToRemove != null)
                {
                    _context.CustomerReservations.Remove(reservationToRemove);
                    //Also take it out of the collection so the listboxes are correct
                    //if the View has to be shown again because of a validation error
                    reservationToUpdate.CustomerReservations.Remove(reservationToRemove);
                }
            }
        }
    }

    private bool ReservationExists(int? id)
    {
        return _context.Reservations.Any(e => e.ID == id);
    }
}
