
using Azure.Core;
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
using OfficeOpenXml;
using OfficeOpenXml.Style;
using System.Drawing;


public class CustomerController : ElephantController
{
    private readonly CarRentalContext _context;
    private readonly IMyEmailSender _emailSender; //This is for part 4b step 3

    public CustomerController(CarRentalContext context, IMyEmailSender emailSender)
    {
        _context = context;
        _emailSender = emailSender; //Send to one or send to many are now available
    }

    // GET: CUSTOMER
    [Authorize(Roles = "Admin,Staff, Supervisor")] 
    public async Task<IActionResult> Index(string? SearchString, int? MembershipTypeID,
        string? actionButton, int? page, int? pageSizeID, string sortDirection = "asc", string sortField = "Customer")
    {
        //List of sort options.
        //NOTE: make sure this array has matching values to the column headings
        string[] sortOptions = new[] { "Customer", "Membership Type" };

        //Count the number of filters applied - start by assuming no filters
        ViewData["Filtering"] = "btn-outline-secondary";
        int numberFilters = 0;
        //Then in each "test" for filtering, add to the count of Filters applied

        PopulateDropDownLists();    //Data for Membership Type Filter DDL

        //Start with Includes but make sure your expression returns an
        //IQueryable<Customer> so we can add filter and sort options later.
        var customers = _context.Customers
                            .Include(c => c.MembershipType)
                            .Include(c => c.CustomerThumbnail)
                            .Include(c => c.CustomerDocuments)
                            .AsNoTracking();

        //Add as many filters as needed
        if (MembershipTypeID.HasValue)
        {
            customers = customers.Where(c => c.MembershipTypeID == MembershipTypeID);
            numberFilters++;
        }
        if (!String.IsNullOrEmpty(SearchString))
        {
            customers = customers.Where(c => c.LastName.ToUpper().Contains(SearchString.ToUpper())
                                   || c.FirstName.ToUpper().Contains(SearchString.ToUpper())
                                   || c.DriverLicense.ToUpper().Contains(SearchString.ToUpper()));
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
        if (sortField == "Membership Type")
        {
            if (sortDirection == "asc")
            {
                customers = customers
                    .OrderBy(c => c.MembershipType.Name)
                    .ThenBy(c => c.LastName)
                    .ThenBy(c => c.FirstName);
            }
            else
            {
                customers = customers
                    .OrderByDescending(c => c.MembershipType.Name)
                    .ThenBy(c => c.LastName)
                    .ThenBy(c => c.FirstName);
            }
        }
        else //Sorting by Customer Name
        {
            if (sortDirection == "asc")
            {
                customers = customers
                    .OrderBy(c => c.LastName)
                    .ThenBy(c => c.FirstName);
            }
            else
            {
                customers = customers
                    .OrderByDescending(c => c.LastName)
                    .ThenByDescending(c => c.FirstName);
            }
        }

        //Set sort for next time
        ViewData["sortField"] = sortField;
        ViewData["sortDirection"] = sortDirection;

        //Handle Paging
        int pageSize = PageSizeHelper.SetPageSize(HttpContext, pageSizeID, ControllerName());
        ViewData["pageSizeID"] = PageSizeHelper.PageSizeList(pageSize);
        var pagedData = await PaginatedList<Customer>.CreateAsync(customers.AsNoTracking(), page ?? 1, pageSize);

        return View(pagedData);
    }

    // GET: CUSTOMER/Details/5
    // The Customer Rentals Master/Detail page is now the Details View for a Customer.
    [Authorize(Roles = "Admin,Staff,Supervisor")]
    public IActionResult Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }
        return RedirectToAction("Index", "CustomerRental", new { CustomerID = id });
    }

    // GET: CUSTOMER/Create
    [Authorize(Roles = "Admin,Staff, Supervisor")]
    public IActionResult Create()
    {
        //Start with a default date so the date input is not blank (0001-01-01)
        Customer customer = new Customer
        {
            DOB = DateTime.Today.AddYears(-25)
        };
        PopulateDropDownLists(customer);
        return View(customer);
    }

    // POST: CUSTOMER/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Staff, Supervisor")]
    public async Task<IActionResult> Create([Bind("ID,FirstName,MiddleName,LastName,Phone,Email,DriverLicense,DOB,MembershipTypeID")] Customer customer,
        IFormFile? thePicture, List<IFormFile> theFiles)
    {
        try
        {
            if (ModelState.IsValid)
            {
                if (thePicture != null) await AddPicture(customer, thePicture);
                await AddDocumentsAsync(customer, theFiles);
                _context.Add(customer);
                await _context.SaveChangesAsync();
                //Send on to add Rentals
                return RedirectToAction("Index", "CustomerRental", new { CustomerID = customer.ID });
            }
        }
        catch (RetryLimitExceededException /* dex */)
        {
            ModelState.AddModelError("", "Unable to save changes after multiple attempts. " +
                "Try again, and if the problem persists, see your system administrator.");
        }
        catch (DbUpdateException dex)
        {
            if (dex.GetBaseException().Message.Contains("UNIQUE constraint failed: Customers.DriverLicense"))
            {
                ModelState.AddModelError("DriverLicense", "Unable to save changes. Remember, you cannot have duplicate Driver License numbers.");
            }
            else
            {
                ModelState.AddModelError("", "Unable to save changes. Try again, and if the problem persists see your system administrator.");
            }
        }

        PopulateDropDownLists(customer);
        return View(customer);
    }

    // GET: CUSTOMER/Edit/5
    [Authorize(Roles = "Admin,Staff, Supervisor")]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var customer = await _context.Customers
            .Include(c => c.MembershipType)
            .Include(c => c.CustomerPhoto)
            .Include(c => c.CustomerDocuments)
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.ID == id);

        if (customer == null)
        {
            return NotFound();
        }

        PopulateDropDownLists(customer);
        return View(customer);
    }

    // POST: CUSTOMER/Edit/5
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Staff, Supervisor")]
    public async Task<IActionResult> Edit(int id, Byte[] RowVersion, string? chkRemoveImage,
        IFormFile? thePicture, List<IFormFile> theFiles)
    {
        //Go get the customer to update
        //Note: we do not include the existing CustomerDocuments here because we only
        //ever add new ones in Edit.  Existing documents are managed in CustomerDocumentController.
        var customerToUpdate = await _context.Customers
            .Include(c => c.MembershipType)
            .Include(c => c.CustomerPhoto)
            .FirstOrDefaultAsync(c => c.ID == id);

        //Check that you got it or exit with a not found error
        if (customerToUpdate == null)
        {
            return NotFound();
        }

        //Put the original RowVersion value in the OriginalValues collection for the entity
        _context.Entry(customerToUpdate).Property("RowVersion").OriginalValue = RowVersion;

        //Try updating it with the values posted
        if (await TryUpdateModelAsync<Customer>(customerToUpdate, "",
            c => c.FirstName, c => c.MiddleName, c => c.LastName, c => c.Phone,
            c => c.Email, c => c.DriverLicense, c => c.DOB, c => c.MembershipTypeID))
        {
            try
            {
                //For the image
                if (chkRemoveImage != null)
                {
                    //If we are just deleting the two versions of the photo, we need to make sure the Change Tracker knows
                    //about them both so go get the Thumbnail since we did not include it.
                    customerToUpdate.CustomerThumbnail = _context.CustomerThumbnails
                        .Where(c => c.CustomerID == customerToUpdate.ID).FirstOrDefault();
                    //Then, setting them to null will cause them to be deleted from the database.
                    customerToUpdate.CustomerPhoto = null;
                    customerToUpdate.CustomerThumbnail = null;
                }
                else
                {
                    if (thePicture != null) await AddPicture(customerToUpdate, thePicture);
                }
                await AddDocumentsAsync(customerToUpdate, theFiles);
                await _context.SaveChangesAsync();
                //Back to the Customer Rentals Master/Detail page
                return RedirectToAction("Index", "CustomerRental", new { CustomerID = customerToUpdate.ID });
            }
            catch (DbUpdateConcurrencyException ex)// Added for concurrency
            {
                var exceptionEntry = ex.Entries.Single();
                var clientValues = (Customer)exceptionEntry.Entity;
                var databaseEntry = exceptionEntry.GetDatabaseValues();
                if (databaseEntry == null)
                {
                    ModelState.AddModelError("",
                        "Unable to save changes. The Customer was deleted by another user.");
                }
                else
                {
                    var databaseValues = (Customer)databaseEntry.ToObject();
                    if (databaseValues.FirstName != clientValues.FirstName)
                        ModelState.AddModelError("FirstName", "Current value: "
                            + databaseValues.FirstName);
                    if (databaseValues.MiddleName != clientValues.MiddleName)
                        ModelState.AddModelError("MiddleName", "Current value: "
                            + databaseValues.MiddleName);
                    if (databaseValues.LastName != clientValues.LastName)
                        ModelState.AddModelError("LastName", "Current value: "
                            + databaseValues.LastName);
                    if (databaseValues.Phone != clientValues.Phone)
                        ModelState.AddModelError("Phone", "Current value: "
                            + databaseValues.PhoneFormatted);
                    if (databaseValues.Email != clientValues.Email)
                        ModelState.AddModelError("Email", "Current value: "
                            + databaseValues.Email);
                    if (databaseValues.DriverLicense != clientValues.DriverLicense)
                        ModelState.AddModelError("DriverLicense", "Current value: "
                            + databaseValues.DriverLicense);
                    if (databaseValues.DOB != clientValues.DOB)
                        ModelState.AddModelError("DOB", "Current value: "
                            + databaseValues.DOB.ToString("yyyy-MM-dd"));
                    //For the foreign key, we need to go to the database to get the information to show
                    if (databaseValues.MembershipTypeID != clientValues.MembershipTypeID)
                    {
                        MembershipType? databaseMembershipType = await _context.MembershipTypes.FirstOrDefaultAsync(m => m.ID == databaseValues.MembershipTypeID);
                        ModelState.AddModelError("MembershipTypeID", $"Current value: {databaseMembershipType?.Name}");
                    }
                    ModelState.AddModelError(string.Empty, "The record you attempted to edit "
                            + "was modified by another user after you received your values. The "
                            + "edit operation was canceled and the current values in the database "
                            + "have been displayed. If you still want to save your version of this record, click "
                            + "the Save button again. Otherwise click the 'Back to the Customer List' hyperlink.");

                    //Final steps before redisplaying: Update RowVersion from the Database
                    //and remove the RowVersion error from the ModelState
                    customerToUpdate.RowVersion = databaseValues.RowVersion ?? Array.Empty<byte>();
                    ModelState.Remove("RowVersion");
                }
            }
            catch (RetryLimitExceededException /* dex */)
            {
                ModelState.AddModelError("", "Unable to save changes after multiple attempts. " +
                    "Try again, and if the problem persists, see your system administrator.");
            }
            catch (DbUpdateException dex)
            {
                if (dex.GetBaseException().Message.Contains("UNIQUE constraint failed: Customers.DriverLicense"))
                {
                    ModelState.AddModelError("DriverLicense", "Unable to save changes. Remember, you cannot have duplicate Driver License numbers.");
                }
                else
                {
                    ModelState.AddModelError("", "Unable to save changes. Try again, and if the problem persists see your system administrator.");
                }
            }
        }
        //Reload the current documents so they show in the View
        customerToUpdate.CustomerDocuments = await _context.CustomerDocuments
            .Where(d => d.CustomerID == customerToUpdate.ID)
            .AsNoTracking()
            .ToListAsync();
        PopulateDropDownLists(customerToUpdate);
        return View(customerToUpdate);
    }

    // GET: CUSTOMER/Delete/5
    [Authorize(Roles = "Admin,Supervisor")]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var customer = await _context.Customers
           .Include(c => c.MembershipType)
           .Include(c => c.CustomerReservations)
               .ThenInclude(cr => cr.Reservation)
               .ThenInclude(r => r.Location)
           .Include(c => c.CustomerPhoto)
           .Include(c => c.CustomerDocuments)
           .AsNoTracking()
           .FirstOrDefaultAsync(m => m.ID == id);

        if (customer == null)
        {
            return NotFound();
        }

        //Added for 4b
        if (User.IsInRole("Supervisor") && !User.IsInRole("Admin") && customer.CreatedBy != User.Identity?.Name) //2
        {
            ModelState.AddModelError("", "As a Supervisor, you cannot delete this Customer " +
                "because you did not enter it into the system.");

            ViewData["NoSubmit"] = "disabled=disabled";

            return View(customer);
        }

        return View(customer);
    }

    // POST: CUSTOMER/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Supervisor")]
    public async Task<IActionResult> DeleteConfirmed(int? id)
    {
        //Note: The CustomerPhoto, CustomerThumbnail and CustomerDocuments (with their FileContent)
        //are removed automatically by Cascade Delete in the database.
        var customer = await _context.Customers
            .Include(c => c.MembershipType)
            .Include(c => c.CustomerReservations)
                .ThenInclude(cr => cr.Reservation)
                .ThenInclude(r => r.Location)
            .Include(c => c.CustomerPhoto)
            .FirstOrDefaultAsync(c => c.ID == id);

        if (customer == null)
        {
            return NotFound();
        }

        //Added for 4b
        if (User.IsInRole("Supervisor") && !User.IsInRole("Admin") && customer.CreatedBy != User.Identity?.Name) //2
        {
            ModelState.AddModelError("", "As a Supervisor, you cannot delete this Customer " +
                "because you did not enter it into the system.");


            ViewData["NoSubmit"] = "disabled=disabled";
            await LoadDocumentsForView(customer);
            return View(customer);
        }

        //Check for Reservations first so we can give a user-friendly message
        if (customer.CustomerReservations.Any())
        {
            ModelState.AddModelError("", "Unable to Delete Customer. Remember, you cannot delete a " +
                "Customer that has Reservations. Remove the Customer from their Reservations first.");
            await LoadDocumentsForView(customer);
            return View(customer);
        }

        try
        {
            _context.Customers.Remove(customer);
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
            //Rentals are not checked above, so the database Restrict rule catches them here
            if (dex.GetBaseException().Message.Contains("FOREIGN KEY constraint failed"))
            {
                ModelState.AddModelError("", "Unable to Delete Customer. Remember, you cannot delete a " +
                    "Customer that has Rentals.");
            }
            else
            {
                ModelState.AddModelError("", "Unable to save changes. Try again, and if the problem" +
                    " persists see your system administrator.");
            }
        }

        await LoadDocumentsForView(customer);
        return View(customer);
    }

    // GET/POST: Customer/Notification/5
    [AutoValidateAntiforgeryToken]
    [Authorize(Roles = "Staff, Supervisor, Admin")]
    public async Task<IActionResult> Notification(int? id, string Subject, string emailContent)
    {
        if (id == null)
        {
            return NotFound();
        }

        Customer? c = await _context.Customers.FindAsync(id);

        if (c == null)
        {
            return NotFound();
        }

        ViewData["id"] = id;
        ViewData["CustomerSummary"] = c.Summary;
        ViewData["CustomerEmail"] = c.Email;

        if (!HttpMethods.IsPost(Request.Method))
        {
            return View();
        }

        if (string.IsNullOrWhiteSpace(Subject) || string.IsNullOrWhiteSpace(emailContent))
        {
            ViewData["Message"] = "You must enter both a Subject and some message Content before sending the message.";
        }
        else
        {
            try
            {
                // Send the email here
                await _emailSender.SendOneAsync(c.Summary, c.Email, Subject, emailContent);
                ViewData["Message"] = "Email sent successfully.";
            }
            catch (Exception ex)
            {
                // Display the error message here
                string errMsg = ex.GetBaseException().Message;
                ViewData["Message"] = "Error: Could not send email to the customer.";
                
            }
        }

        return View();
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CustomerRentalsReport(int? page, int? pageSizeID)
    {
        var sumQ = GetCustomerRentalSummaries(); //Returns the filtered query

        int pageSize = PageSizeHelper.SetPageSize(HttpContext, pageSizeID, "CustomerRentalsReport");

        ViewData["pageSizeID"] = PageSizeHelper.PageSizeList(pageSize);

        var pagedData = await PaginatedList<CustomerRentalsReportVM>
            .CreateAsync(sumQ.AsNoTracking(), page ?? 1, pageSize);

        return View(pagedData);

    }

    private IQueryable<CustomerRentalsReportVM> GetCustomerRentalSummaries()
    {
        return _context.Customers
                .Include(a => a.Rentals)
                .ThenInclude(r => r.RentalVehicles)
                .ThenInclude(rv => rv.Vehicle)
                //.GroupBy(a => new {a.CustomerID, a.CustomerSummary}) when do propertys become gourps and when do they not

                .Select(c => new CustomerRentalsReportVM
                {
                    ID = c.ID,
                    Customer = c.Summary,
                    AVG_Daily_Rate = c.Rentals
                                        .SelectMany(r => r.RentalVehicles) //This step combines the multiple records
                                        .Average(rv => (double?)rv.Vehicle.DailyRate),
                    Highest_Daily_Rate = c.Rentals
                                        .SelectMany(r => r.RentalVehicles) //This step combines the multiple records
                                        .Max(rv => (double?)rv.Vehicle.DailyRate),
                    Lowest_Daily_Rate = c.Rentals
                                        .SelectMany(r => r.RentalVehicles) //This step combines the multiple records
                                        .Min(rv => (double?)rv.Vehicle.DailyRate),
                    TotalRentals = c.Rentals.Count,
                    DiffentVehicles = c.Rentals
                                        .SelectMany(r => r.RentalVehicles) //Makes the rental vehicles into one big group of rental vehicles
                                        .Select(rv => rv.VehicleID) //Selects only the VehicleIDS
                                        .Distinct() //Removes the duplicates
                                        .Count() //returns the finals answer
                });
    }

    [Authorize(Roles = "Admin")]
    public IActionResult DownloadCustomerRentals()
    {
        var sumQ = GetCustomerRentalSummaries().AsNoTracking();

        //Count how many rows we will have
        int numRows = sumQ.Count();

        if(numRows > 0)
        {

            using (ExcelPackage excel = new ExcelPackage())
            {
                // Row 1: Report Title
                var workSheet = excel.Workbook.Worksheets.Add("Customer Rentals Report"); //Name of the worksheet

                workSheet.Cells[1, 1].Value = "Customer Rentals Report";
                using (ExcelRange Rng = workSheet.Cells[1, 1, 1, 7])
                {
                    Rng.Merge = true; //Merge columns start and end range
                    Rng.Style.Font.Bold = true; //Font should be bold
                    Rng.Style.Font.Size = 18;
                    Rng.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                }

                // Row 2: Generation date
                DateTime utcDate = DateTime.UtcNow;
                TimeZoneInfo esTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Eastern Standard Time");
                DateTime localDate = TimeZoneInfo.ConvertTimeFromUtc(utcDate, esTimeZone);
                using (ExcelRange Rng = workSheet.Cells[2, 7])
                {
                    Rng.Value = "Created on: " + localDate.ToShortDateString() + " at: " + localDate.ToShortTimeString();
                    Rng.Style.Font.Bold = true; //Font should be bold
                    Rng.Style.Font.Size = 12;
                    Rng.Style.HorizontalAlignment = ExcelHorizontalAlignment.Right;

                }

                // Row 3: and Beyond Coulumn headings and data
                workSheet.Cells[3, 1].LoadFromCollection(sumQ, true);

                // Calculate total numbaer of rentals
                //Rentals at the bottom
                using (ExcelRange totalRentals = workSheet.Cells[numRows + 4, 6])
                {
                    totalRentals.Formula = "SUM(" + workSheet.Cells[4, 6].Address + ":" + workSheet.Cells[numRows + 3, 6].Address + ")"; //=SUM(F4:F10) Formula means create a calculation
                    totalRentals.Style.Font.Bold = true;
                    totalRentals.Style.Numberformat.Format = "#,##0";
                }
                workSheet.Cells[numRows + 4, 1].Value = "Total Customers:";

                // Display total number of customers
                //Rentals at the bottom
                using (ExcelRange totalCustomers = workSheet.Cells[numRows + 4, 2])
                {
                    totalCustomers.Value = numRows; //numRows represents customers, vlaue assigns a vlaue we already have stored
                    totalCustomers.Style.Font.Bold = true;
                    totalCustomers.Style.Numberformat.Format = "#,##0";
                    totalCustomers.Style.Fill.PatternType = ExcelFillStyle.Solid;
                    totalCustomers.Style.Fill.BackgroundColor.SetColor(Color.LightGreen);
                }
                workSheet.Cells[numRows + 4, 5].Value = "Total Rentals:";

                using (ExcelRange finalRow = workSheet.Cells[numRows + 4, 1, numRows + 4, 7])
                {
                    finalRow.Style.Font.Bold = true;
                    finalRow.Style.Fill.PatternType = ExcelFillStyle.Solid;
                    finalRow.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(217, 238, 225));
                }


                //Create three currency columns
                workSheet.Cells[4, 3, numRows + 3, 5].Style.Numberformat.Format = "$###,##0.00";
                //Cells[startRow, startColumn, endRow, endColumn]

                using (ExcelRange headings = workSheet.Cells[3, 1, 3, 7])
                {
                    headings.Style.Font.Bold = true;
                    headings.Style.Fill.PatternType = ExcelFillStyle.Solid;
                    headings.Style.Fill.BackgroundColor.SetColor(Color.LightBlue);
                }

                //Autofit columns
                workSheet.Cells.AutoFitColumns();

                try
                {
                    Byte[] theData = excel.GetAsByteArray(); //Downloadble binary data
                    string filename = "CustomerRentalsReport.xlsx"; //Determines the filename
                    string mimeType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"; //Tells the browser what type of file it is

                    return File(theData, mimeType, filename); //Sends to the browser for download
                }
                catch (Exception)
                {
                    return BadRequest("Could not build and download the file."); //Handles any errors
                }
            }  
        }
        return NotFound("No data.");
    }

    [Authorize(Roles = "Admin, Supervisor")]
    public async Task<FileContentResult> Download(int id)
    {
        var theFile = await _context.UploadedFiles
            .Include(d => d.FileContent)
            .Where(f => f.ID == id)
            .FirstOrDefaultAsync();

        if (theFile?.FileContent?.Content == null || theFile.MimeType == null)
        {
            return new FileContentResult(Array.Empty<byte>(), "application/octet-stream");
        }

        return File(theFile.FileContent.Content, theFile.MimeType, theFile.FileName);
    }

    private async Task AddPicture(Customer customer, IFormFile? thePicture)
    {
        //Get the picture and save it with the Customer (2 sizes)
        if (thePicture != null)
        {
            string mimeType = thePicture.ContentType;
            long fileLength = thePicture.Length;
            if (!(mimeType == "" || fileLength == 0))//Looks like we have a file!!!
            {
                if (mimeType.Contains("image"))
                {
                    using var memoryStream = new MemoryStream();
                    await thePicture.CopyToAsync(memoryStream);
                    var pictureArray = memoryStream.ToArray();//Gives us the Byte[]

                    //Check if we are replacing or creating new
                    if (customer.CustomerPhoto != null)
                    {
                        //We already have pictures so just replace the Byte[]
                        customer.CustomerPhoto.Content = ResizeImage.ShrinkImageWebp(pictureArray, 500, 600);

                        //Get the Thumbnail so we can update it.  Remember we didn't include it
                        customer.CustomerThumbnail = _context.CustomerThumbnails.Where(c => c.CustomerID == customer.ID).FirstOrDefault();
                        if (customer.CustomerThumbnail != null)
                        {
                            customer.CustomerThumbnail.Content = ResizeImage.ShrinkImageWebp(pictureArray, 75, 90);
                        }
                    }
                    else //No pictures saved so start new
                    {
                        customer.CustomerPhoto = new CustomerPhoto
                        {
                            Content = ResizeImage.ShrinkImageWebp(pictureArray, 500, 600),
                            MimeType = "image/webp"
                        };
                        customer.CustomerThumbnail = new CustomerThumbnail
                        {
                            Content = ResizeImage.ShrinkImageWebp(pictureArray, 75, 90),
                            MimeType = "image/webp"
                        };
                    }
                }
            }
        }
    }

    private async Task AddDocumentsAsync(Customer customer, List<IFormFile> theFiles)
    {
        if (customer == null || theFiles == null)
            return;

        foreach (var f in theFiles)
        {
            if (f != null)
            {
                string mimeType = f.ContentType;
                string fileName = Path.GetFileName(f.FileName);
                long fileLength = f.Length;

                if (!string.IsNullOrWhiteSpace(fileName) && fileLength > 0)
                {
                    using var memoryStream = new MemoryStream();
                    await f.CopyToAsync(memoryStream);

                    var document = new CustomerDocument
                    {
                        MimeType = mimeType,
                        FileName = fileName,
                        FileContent = new FileContent
                        {
                            Content = memoryStream.ToArray()
                        }
                    };

                    customer.CustomerDocuments.Add(document);
                }
            }
        }
    }

    //Loads the list of documents (without their content) when redisplaying the Delete View
    private async Task LoadDocumentsForView(Customer customer)
    {
        customer.CustomerDocuments = await _context.CustomerDocuments
            .Where(d => d.CustomerID == customer.ID)
            .AsNoTracking()
            .ToListAsync();
    }

    // Populates the Membership Type dropdown and selects the customer's current membership when editing.
    private void PopulateDropDownLists(Customer? customer = null)
    {
        var mQuery = from m in _context.MembershipTypes
                     orderby m.Name
                     select m;

        ViewData["MembershipTypeID"] = new SelectList(mQuery, "ID", "Name", customer?.MembershipTypeID);
    }

    private bool CustomerExists(int? id)
    {
        return _context.Customers.Any(e => e.ID == id);
    }
}
