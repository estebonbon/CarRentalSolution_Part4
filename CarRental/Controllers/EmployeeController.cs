
using CarRental.CustomControllers;
using CarRental.Data;
using CarRental.Models;
using CarRental.Utilities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

public class EmployeeController : ElephantController
{
    private readonly CarRentalContext _context;

    public EmployeeController(CarRentalContext context)
    {
        _context = context;
    }

    // GET: EMPLOYEE
    [Authorize(Roles = "Admin, Staff, Supervisor")]
    public async Task<IActionResult> Index(string? SearchString, string? StatusFilter,
        string? actionButton, int? page, int? pageSizeID, string sortDirection = "asc", string sortField = "Employee")
    {
        //List of sort options.
        //NOTE: make sure this array has matching values to the column headings
        string[] sortOptions = new[] { "Employee", "Hire Date" };

        //Count the number of filters applied - start by assuming no filters
        ViewData["Filtering"] = "btn-outline-secondary";
        int numberFilters = 0;
        //Then in each "test" for filtering, add to the count of Filters applied

        //Select List for the Active/Inactive Filter
        ViewData["StatusFilter"] = new SelectList(new[] { "Active", "Inactive" });

        //Make sure your expression returns an
        //IQueryable<Employee> so we can add filter and sort options later.
        var employees = _context.Employees.AsNoTracking();

        //Add as many filters as needed
        if (!String.IsNullOrEmpty(StatusFilter))
        {
            employees = employees.Where(e => e.IsActive == (StatusFilter == "Active"));
            numberFilters++;
        }
        if (!String.IsNullOrEmpty(SearchString))
        {
            employees = employees.Where(e => e.LastName.ToUpper().Contains(SearchString.ToUpper())
                                   || e.FirstName.ToUpper().Contains(SearchString.ToUpper()));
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
        if (sortField == "Hire Date")
        {
            if (sortDirection == "asc")
            {
                employees = employees
                    .OrderBy(e => e.HireDate)
                    .ThenBy(e => e.LastName)
                    .ThenBy(e => e.FirstName);
            }
            else
            {
                employees = employees
                    .OrderByDescending(e => e.HireDate)
                    .ThenBy(e => e.LastName)
                    .ThenBy(e => e.FirstName);
            }
        }
        else //Sorting by Employee Name
        {
            if (sortDirection == "asc")
            {
                employees = employees
                    .OrderBy(e => e.LastName)
                    .ThenBy(e => e.FirstName);
            }
            else
            {
                employees = employees
                    .OrderByDescending(e => e.LastName)
                    .ThenByDescending(e => e.FirstName);
            }
        }

        //Set sort for next time
        ViewData["sortField"] = sortField;
        ViewData["sortDirection"] = sortDirection;

        //Handle Paging
        int pageSize = PageSizeHelper.SetPageSize(HttpContext, pageSizeID, ControllerName());
        ViewData["pageSizeID"] = PageSizeHelper.PageSizeList(pageSize);
        var pagedData = await PaginatedList<Employee>.CreateAsync(employees.AsNoTracking(), page ?? 1, pageSize);

        return View(pagedData);
    }

    // GET: EMPLOYEE/Details/5
    [Authorize(Roles = "Admin, Staff, Supervisor")]
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var employee = await _context.Employees
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.ID == id);

        if (employee == null)
        {
            return NotFound();
        }

        return View(employee);
    }

    // GET: EMPLOYEE/Create
    [Authorize(Roles = "Admin, Supervisor")]
    public IActionResult Create()
    {
        Employee employee = new Employee();
        employee.HireDate = DateTime.Today;
        return View(employee);
    }

    // POST: EMPLOYEE/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin, Supervisor")]
    public async Task<IActionResult> Create([Bind("ID,FirstName,MiddleName,LastName,Phone,Email,HireDate,IsActive")] Employee employee)
    {
        try
        {
            if (ModelState.IsValid)
            {
                _context.Add(employee);
                await _context.SaveChangesAsync();
                var returnUrl = ViewData["returnURL"]?.ToString();
                if (string.IsNullOrEmpty(returnUrl))
                {
                    return RedirectToAction(nameof(Index));
                }
                return Redirect(returnUrl);
            }
        }
        catch (DbUpdateException dex)
        {
            if (dex.GetBaseException().Message.Contains("UNIQUE constraint failed: Employees.Email"))
            {
                ModelState.AddModelError("Email", "Unable to save changes. Remember, you cannot have duplicate Email addresses.");
            }
            else
            {
                ModelState.AddModelError("", "Unable to save changes. Try again, and if the problem persists see your system administrator.");
            }
        }

        return View(employee);
    }

    // GET: EMPLOYEE/Edit/5
    [Authorize(Roles = "Admin, Supervisor")]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var employee = await _context.Employees.FindAsync(id);

        if (employee == null)
        {
            return NotFound();
        }

        return View(employee);
    }

    // POST: EMPLOYEE/Edit/5
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin, Supervisor")]
    public async Task<IActionResult> Edit(int id)
    {
        //Go get the Employee to update
        var employeeToUpdate = await _context.Employees.FirstOrDefaultAsync(e => e.ID == id);

        //Check that you got it or exit with a not found error
        if (employeeToUpdate == null)
        {
            return NotFound();
        }

        //Try updating it with the values posted
        if (await TryUpdateModelAsync<Employee>(employeeToUpdate, "",
                e => e.FirstName, e => e.MiddleName, e => e.LastName, e => e.Phone,
                e => e.Email, e => e.HireDate, e => e.IsActive))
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
            catch (DbUpdateConcurrencyException)
            {
                if (!EmployeeExists(employeeToUpdate.ID))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }
            catch (DbUpdateException dex)
            {
                if (dex.GetBaseException().Message.Contains("UNIQUE constraint failed: Employees.Email"))
                {
                    ModelState.AddModelError("Email", "Unable to save changes. Remember, you cannot have duplicate Email addresses.");
                }
                else
                {
                    ModelState.AddModelError("", "Unable to save changes. Try again, and if the problem persists see your system administrator.");
                }
            }
        }
        return View(employeeToUpdate);
    }

    // GET: EMPLOYEE/Delete/5
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var employee = await _context.Employees
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.ID == id);

        if (employee == null)
        {
            return NotFound();
        }

        return View(employee);
    }

    // POST: EMPLOYEE/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteConfirmed(int? id)
    {
        var employee = await _context.Employees
            .FirstOrDefaultAsync(m => m.ID == id);

        if (employee == null)
        {
            return NotFound();
        }

        try
        {
            _context.Employees.Remove(employee);
            await _context.SaveChangesAsync();
            var returnUrl = ViewData["returnURL"]?.ToString();
            if (string.IsNullOrEmpty(returnUrl))
            {
                return RedirectToAction(nameof(Index));
            }
            return Redirect(returnUrl);
        }
        catch (DbUpdateException dex)
        {
            if (dex.GetBaseException().Message.Contains("FOREIGN KEY constraint failed"))
            {
                ModelState.AddModelError("", "Unable to Delete Employee. Remember, you cannot delete an " +
                    "Employee that has Reservations or Rentals assigned.");
            }
            else
            {
                ModelState.AddModelError("", "Unable to save changes. Try again, and if the problem" +
                    " persists see your system administrator.");
            }
        }
        return View(employee);
    }

    private bool EmployeeExists(int? id)
    {
        return _context.Employees.Any(e => e.ID == id);
    }
}
