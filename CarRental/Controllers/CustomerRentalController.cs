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

/// <summary>
/// Master/Detail page for the Rentals of ONE Customer.
/// The Model of the Index View is the list of Rentals (the Detail records), so we can Sort, Filter and Page them.
/// The Customer (the Master record) is put in ViewBag and shown at the top of the page with a partial view.
/// </summary>
public class CustomerRentalController : ElephantController
{
    private readonly CarRentalContext _context;

    public CustomerRentalController(CarRentalContext context)
    {
        _context = context;
    }

    // GET: CUSTOMERRENTAL?CustomerID=5
    [Authorize(Roles = "Admin,Staff,Supervisor")]
    public async Task<IActionResult> Index(int? CustomerID, int? page, int? pageSizeID,
        string? RentalStatus, int? EmployeeID, int? VehicleID, string? SearchString, string? actionButton,
        string sortDirection = "desc", string sortField = "Pickup Date")
    {
        //Get the URL with the last filter, sort and page parameters from THE CUSTOMER Index View
        ViewData["returnURL"] = MaintainURL.ReturnURL(HttpContext, "Customer");

        if (!CustomerID.HasValue)
        {
            //Go back to the proper return URL for the Customer controller
            return Redirect(ViewData["returnURL"]?.ToString() ?? "/Customer");
        }

        //Now get the MASTER record, the Customer, so it can be displayed at the top of the screen
        Customer? customer = await _context.Customers
            .Include(c => c.MembershipType)
            .Include(c => c.CustomerPhoto)
            .Include(c => c.CustomerDocuments)
            .Include(c => c.CustomerReservations)
                .ThenInclude(cr => cr.Reservation)
                .ThenInclude(r => r!.Location)
            .Where(c => c.ID == CustomerID.GetValueOrDefault())
            .AsNoTracking()
            .FirstOrDefaultAsync();

        if (customer == null)
        {
            return Redirect(ViewData["returnURL"]?.ToString() ?? "/Customer");
        }

        ViewBag.Customer = customer;

        //BONUS: Quick summary of the Customer's Rentals for the top of the page
        ViewData["RentalCount"] = await _context.Rentals.CountAsync(r => r.CustomerID == customer.ID);

        //Data for the filter dropdowns
        PopulateFilterDropDownLists(customer.ID, RentalStatus);

        //Count the number of filters applied - start by assuming no filters
        ViewData["Filtering"] = "btn-outline-secondary";
        int numberFilters = 0;
        //Then in each "test" for filtering, add to the count of Filters applied

        //NOTE: make sure this array has matching values to the column headings
        string[] sortOptions = new[] { "Rental #", "Pickup Date", "Return Date", "Employee" };

        var rentals = _context.Rentals
            .Include(r => r.Employee)
            .Include(r => r.RentalVehicles
                .OrderBy(rv => rv.Vehicle!.Make)
                .ThenBy(rv => rv.Vehicle!.Model))
                .ThenInclude(rv => rv.Vehicle)
            .Where(r => r.CustomerID == CustomerID.GetValueOrDefault());

        //Add as many filters as needed
        if (RentalStatus == "In Use")
        {
            rentals = rentals.Where(r => r.ReturnDate == null);
            numberFilters++;
        }
        else if (RentalStatus == "Returned")
        {
            rentals = rentals.Where(r => r.ReturnDate != null);
            numberFilters++;
        }
        if (EmployeeID.HasValue)
        {
            rentals = rentals.Where(r => r.EmployeeID == EmployeeID);
            numberFilters++;
        }
        if (VehicleID.HasValue)
        {
            rentals = rentals.Where(r => r.RentalVehicles.Any(rv => rv.VehicleID == VehicleID));
            numberFilters++;
        }
        if (!String.IsNullOrEmpty(SearchString))
        {
            rentals = rentals.Where(r => r.RentalNumber.ToUpper().Contains(SearchString.ToUpper()));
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
        if (!String.IsNullOrEmpty(actionButton)) //Form Submitted so lets sort!
        {
            page = 1;//Reset back to first page when sorting or filtering

            if (sortOptions.Contains(actionButton))//Change of sort is requested
            {
                if (actionButton == sortField) //Reverse order on same field
                {
                    sortDirection = sortDirection == "asc" ? "desc" : "asc";
                }
                sortField = actionButton;//Sort by the button clicked
            }
        }

        //Now we know which field and direction to sort by.
        if (sortField == "Rental #")
        {
            if (sortDirection == "asc")
            {
                rentals = rentals
                    .OrderBy(r => r.RentalNumber);
            }
            else
            {
                rentals = rentals
                    .OrderByDescending(r => r.RentalNumber);
            }
        }
        else if (sortField == "Return Date")
        {
            if (sortDirection == "asc")
            {
                rentals = rentals
                    .OrderBy(r => r.ReturnDate)
                    .ThenBy(r => r.RentalNumber);
            }
            else
            {
                rentals = rentals
                    .OrderByDescending(r => r.ReturnDate)
                    .ThenBy(r => r.RentalNumber);
            }
        }
        else if (sortField == "Employee")
        {
            if (sortDirection == "asc")
            {
                rentals = rentals
                    .OrderBy(r => r.Employee!.LastName)
                    .ThenBy(r => r.Employee!.FirstName);
            }
            else
            {
                rentals = rentals
                    .OrderByDescending(r => r.Employee!.LastName)
                    .ThenByDescending(r => r.Employee!.FirstName);
            }
        }
        else //Pickup Date
        {
            if (sortDirection == "asc")
            {
                rentals = rentals
                    .OrderBy(r => r.PickupDate)
                    .ThenBy(r => r.RentalNumber);
            }
            else
            {
                rentals = rentals
                    .OrderByDescending(r => r.PickupDate)
                    .ThenBy(r => r.RentalNumber);
            }
        }
        //Set sort for next time
        ViewData["sortField"] = sortField;
        ViewData["sortDirection"] = sortDirection;

        //Handle Paging
        int pageSize = PageSizeHelper.SetPageSize(HttpContext, pageSizeID, ControllerName());
        ViewData["pageSizeID"] = PageSizeHelper.PageSizeList(pageSize);

        var pagedData = await PaginatedList<Rental>.CreateAsync(rentals.AsNoTracking(), page ?? 1, pageSize);

        return View(pagedData);
    }

    // GET: CUSTOMERRENTAL/Add
    [Authorize(Roles = "Admin,Staff,Supervisor")]
    public async Task<IActionResult> Add(int? CustomerID, string? CustomerName)
    {
        if (!CustomerID.HasValue)
        {
            return Redirect(ViewData["returnURL"]?.ToString() ?? "/Customer");
        }

        ViewData["CustomerName"] = CustomerName;

        //The new Rental belongs to the selected Customer.
        //Start with today's date so the date input is not blank (0001-01-01)
        Rental rental = new Rental()
        {
            CustomerID = CustomerID.GetValueOrDefault(),
            RentalNumber = "RN-" + Random.Shared.Next(10000, 100000),
            PickupDate = DateTime.Today
        };

        await PopulateAssignedVehicleDataAsync(rental);
        PopulateDropDownLists();
        return View(rental);
    }

    // POST: CUSTOMERRENTAL/Add
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Staff, Supervisor")]
    public async Task<IActionResult> Add([Bind("RentalNumber,PickupDate,ReturnDate,EmployeeID,CustomerID")] Rental rental,
        string[] selectedOptions, string? CustomerName)
    {
        try
        {
            //Add the selected Vehicles
            await UpdateRentalVehiclesAsync(selectedOptions, rental);
            ValidateReturnDate(rental);

            if (ModelState.IsValid)
            {
                _context.Add(rental);
                await _context.SaveChangesAsync();
                return Redirect(ViewData["returnURL"]?.ToString() ?? "/Customer");
            }
        }
        catch (RetryLimitExceededException /* dex */)//This is a Transaction in the Database!
        {
            ModelState.AddModelError("", "Unable to save changes after multiple attempts. " +
                "Try again, and if the problem persists, see your system administrator.");
        }
        catch (DbUpdateException dex)
        {
            if (dex.GetBaseException().Message.Contains("UNIQUE constraint failed: Rentals.RentalNumber"))
            {
                ModelState.AddModelError("RentalNumber", "Unable to save changes. Remember, you cannot have duplicate Rental numbers.");
            }
            else
            {
                ModelState.AddModelError("", "Unable to save changes. Try again, and if the problem persists see your system administrator.");
            }
        }

        //Validation Error so give the user another chance.
        await PopulateAssignedVehicleDataAsync(rental);
        PopulateDropDownLists(rental);
        ViewData["CustomerName"] = CustomerName;
        return View(rental);
    }

    // GET: CUSTOMERRENTAL/Update/5
    [Authorize(Roles = "Admin,Staff, Supervisor")]
    public async Task<IActionResult> Update(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var rental = await _context.Rentals
            .Include(r => r.Customer)
            .Include(r => r.RentalVehicles)
                .ThenInclude(rv => rv.Vehicle)
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.ID == id);

        if (rental == null)
        {
            return NotFound();
        }

        ViewData["CustomerName"] = rental.Customer?.Summary;
        await PopulateAssignedVehicleDataAsync(rental);
        PopulateDropDownLists(rental);
        return View(rental);
    }
    

    // POST: CUSTOMERRENTAL/Update/5
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Staff,Supervisor")]
    public async Task<IActionResult> Update(int id, string[] selectedOptions)
    {
        //Go get the Rental to update.
        //Note: we do not Include the Customer here because TryUpdateModelAsync
        //would validate the whole Customer record along with the Rental.
        var rentalToUpdate = await _context.Rentals
            .Include(r => r.RentalVehicles)
                .ThenInclude(rv => rv.Vehicle)
            .FirstOrDefaultAsync(m => m.ID == id);

        //Check that you got it or exit with a not found error
        if (rentalToUpdate == null)
        {
            return NotFound();
        }

        //Update the Vehicles on the Rental
        await UpdateRentalVehiclesAsync(selectedOptions, rentalToUpdate);

        //Try updating it with the values posted.
        //Note: CustomerID is NOT in the list, so the Rental always stays with the same Customer.
        if (await TryUpdateModelAsync<Rental>(rentalToUpdate, "", r => r.PickupDate, r => r.ReturnDate, r => r.EmployeeID))
        {
            ValidateReturnDate(rentalToUpdate);
            if (ModelState.IsValid)
            {
                try
                {
                    await _context.SaveChangesAsync();
                    return Redirect(ViewData["returnURL"]?.ToString() ?? "/Customer");
                }
                catch (RetryLimitExceededException /* dex */)
                {
                    ModelState.AddModelError("", "Unable to save changes after multiple attempts. " +
                        "Try again, and if the problem persists, see your system administrator.");
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!RentalExists(rentalToUpdate.ID))
                    {
                        ModelState.AddModelError("", "Unable to save changes. The Rental was deleted by another user.");
                    }
                    else
                    {
                        ModelState.AddModelError("", "Unable to save changes. The Rental was changed by another user. " +
                            "Go back to the list and try again.");
                    }
                }
                catch (DbUpdateException dex)
                {
                    if (dex.GetBaseException().Message.Contains("UNIQUE constraint failed: Rentals.RentalNumber"))
                    {
                        ModelState.AddModelError("RentalNumber", "Unable to save changes. Remember, you cannot have duplicate Rental numbers.");
                    }
                    else
                    {
                        ModelState.AddModelError("", "Unable to save changes. Try again, and if the problem persists see your system administrator.");
                    }
                }
            }
        }

        //Validation Error so give the user another chance.
        var customer = await _context.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.ID == rentalToUpdate.CustomerID);
        ViewData["CustomerName"] = customer?.Summary;
        await PopulateAssignedVehicleDataAsync(rentalToUpdate);
        PopulateDropDownLists(rentalToUpdate);
        return View(rentalToUpdate);
    }

    // GET: CUSTOMERRENTAL/Remove/5
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Remove(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var rental = await _context.Rentals
            .Include(r => r.Customer)
            .Include(r => r.Employee)
            .Include(r => r.RentalVehicles)
                .ThenInclude(rv => rv.Vehicle)
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.ID == id);

        if (rental == null)
        {
            return NotFound();
        }

        return View(rental);
    }

    // POST: CUSTOMERRENTAL/Remove/5
    [HttpPost, ActionName("Remove")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> RemoveConfirmed(int id)
    {
        var rental = await _context.Rentals
            .Include(r => r.Customer)
            .Include(r => r.Employee)
            .Include(r => r.RentalVehicles)
                .ThenInclude(rv => rv.Vehicle)
            .FirstOrDefaultAsync(m => m.ID == id);

        //Verify that the Rental exists before attempting deletion
        if (rental == null)
        {
            return NotFound();
        }

        try
        {
            //Cascade Delete removes the RentalVehicle records too
            _context.Rentals.Remove(rental);
            await _context.SaveChangesAsync();
            return Redirect(ViewData["returnURL"]?.ToString() ?? "/Customer");
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError("", "Unable to remove the Rental. Try again, and if the problem " +
                "persists see your system administrator.");
        }

        return View(rental);
    }

    /// <summary>
    /// A Rental cannot be returned before it was picked up.
    /// </summary>
    private void ValidateReturnDate(Rental rental)
    {
        if (rental.ReturnDate.HasValue && rental.ReturnDate.Value.Date < rental.PickupDate.Date)
        {
            ModelState.AddModelError("ReturnDate", "Return date cannot be before the pickup date.");
        }
    }

    #region Filter DropDownLists for the Index

    /// <summary>
    /// Filter lists only show the Employees and Vehicles that appear
    /// in this Customer's Rentals, so the lists stay short.
    /// </summary>
    private void PopulateFilterDropDownLists(int customerID, string? rentalStatus)
    {
        ViewData["RentalStatus"] = new SelectList(new[] { "In Use", "Returned" }, rentalStatus);

        var employees = _context.Employees
            .Where(e => e.Rentals.Any(r => r.CustomerID == customerID))
            .OrderBy(e => e.LastName)
            .ThenBy(e => e.FirstName)
            .ToList();
        ViewData["EmployeeID"] = new SelectList(employees, "ID", "Summary");

        var vehicles = _context.Vehicles
            .Where(v => v.RentalVehicles.Any(rv => rv.Rental!.CustomerID == customerID))
            .OrderBy(v => v.Make)
            .ThenBy(v => v.Model)
            .ThenBy(v => v.LicensePlate)
            .ToList();
        ViewData["VehicleID"] = new SelectList(vehicles, "ID", "LicensePlateSummary");
    }

    #endregion

    #region Add/Update DropDownList and ListBoxes

    // Populates the Employee dropdown and selects the Rental's current value when updating.
    // There is no Customer dropdown because the Rental always belongs to the selected Customer.
    private void PopulateDropDownLists(Rental? rental = null)
    {
        ViewData["EmployeeID"] = EmployeeSelectList(rental?.EmployeeID);
    }

    private SelectList EmployeeSelectList(int? selectedId)
    {
        //Only Active Employees can be assigned, but keep the current Employee
        //in the list when updating an older Rental
        return new SelectList(_context.Employees
            .Where(e => e.IsActive || e.ID == selectedId)
            .OrderBy(e => e.LastName)
            .ThenBy(e => e.FirstName), "ID", "Summary", selectedId);
    }

    /// <summary>
    /// Prepares the two MultiSelectLists for the listboxes:
    /// Vehicles already on the Rental (Selected) and all other Vehicles (Available).
    /// </summary>
    /// <param name="rental">The Rental entity with included RentalVehicles</param>
    private async Task PopulateAssignedVehicleDataAsync(Rental rental)
    {
        var allVehicles = await _context.Vehicles
            .OrderBy(v => v.Make)
            .ThenBy(v => v.Model)
            .ThenBy(v => v.LicensePlate)
            .ToListAsync();

        var assignedVehicleIds = new HashSet<int>(rental.RentalVehicles?.Select(rv => rv.VehicleID) ?? Enumerable.Empty<int>());

        var selected = new List<ListOptionVM>();
        var available = new List<ListOptionVM>();

        foreach (var vehicle in allVehicles)
        {
            var option = new ListOptionVM
            {
                ID = vehicle.ID,
                DisplayText = vehicle.Summary + " (" + vehicle.LicensePlate + ")"
            };

            if (assignedVehicleIds.Contains(vehicle.ID))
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
    /// Updates the RentalVehicles for a Rental to match the Selected listbox.
    /// </summary>
    /// <param name="selectedOptions">IDs of the selected Vehicles</param>
    /// <param name="rentalToUpdate">The Rental entity to update</param>
    private async Task UpdateRentalVehiclesAsync(string[] selectedOptions, Rental rentalToUpdate)
    {
        if (selectedOptions == null || selectedOptions.Length == 0)
        {
            //A Rental must include at least one Vehicle
            ModelState.AddModelError("", "You must select at least one Vehicle for the Rental.");
            return;
        }

        var selectedIds = selectedOptions.Select(int.Parse).ToHashSet();
        var currentIds = rentalToUpdate.RentalVehicles.Select(rv => rv.VehicleID).ToHashSet();

        var allVehicles = await _context.Vehicles.ToListAsync();

        foreach (var vehicle in allVehicles)
        {
            var vehicleId = vehicle.ID;
            var isSelected = selectedIds.Contains(vehicleId);
            var isCurrentlyAssigned = currentIds.Contains(vehicleId);

            if (isSelected && !isCurrentlyAssigned)
            {
                rentalToUpdate.RentalVehicles.Add(new RentalVehicle
                {
                    VehicleID = vehicleId,
                    RentalID = rentalToUpdate.ID
                });
            }

            if (!isSelected && isCurrentlyAssigned)
            {
                var vehicleToRemove = rentalToUpdate.RentalVehicles.FirstOrDefault(rv => rv.VehicleID == vehicleId);

                if (vehicleToRemove != null)
                {
                    _context.RentalVehicles.Remove(vehicleToRemove);
                    //Also take it out of the collection so the listboxes are correct
                    //if the View has to be shown again because of a validation error
                    rentalToUpdate.RentalVehicles.Remove(vehicleToRemove);
                }
            }
        }
    }

    #endregion

    private bool RentalExists(int? id)
    {
        return _context.Rentals.Any(e => e.ID == id);
    }
}
