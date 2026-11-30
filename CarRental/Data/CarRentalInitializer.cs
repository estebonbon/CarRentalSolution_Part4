using CarRental.Models;
using CarRental.Utilities;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace CarRental.Data
{
    public static class CarRentalInitializer
    {
        /// <summary>
        /// Prepares the Database and seeds data as required
        /// </summary>
        /// <param name="serviceProvider">DI Container</param>
        /// <param name="DeleteDatabase">Delete the database and start from scratch</param>
        /// <param name="UseMigrations">Use Migrations or EnsureCreated</param>
        /// <param name="SeedSampleData">Add optional sample data</param>
        public static void Initialize(IServiceProvider serviceProvider,
            bool DeleteDatabase = false, bool UseMigrations = true, bool SeedSampleData = true)
        {

            using (var context = new CarRentalContext(
                serviceProvider.GetRequiredService<DbContextOptions<CarRentalContext>>()))
            {
                //Refresh the database as per the parameter options
                #region Prepare the Database
                try
                {
                    //Note: .CanConnect() will return false if the database is not there!
                    if (DeleteDatabase || !context.Database.CanConnect())
                    {
                        if (!SqLiteDBUtility.ReallyEnsureDeleted(context)) //Delete the existing version
                        {
                            Debug.WriteLine("Could not clear the old version " +
                                "of the database out of the way.  You will need to exit " +
                                "Visual Studio and try to do it manually.");
                        }
                        if (UseMigrations)
                        {
                            context.Database.Migrate(); //Create the Database and apply all migrations
                        }
                        else
                        {
                            context.Database.EnsureCreated(); //Create and update the database as per the Model
                        }
                        //Here is a good place to create any additional database objects such as Triggers or Views
                        //----------------------------------------------------------------------------------------
                        //Create the Triggers for the Customer RowVersion (Concurrency Control)
                        //SQLite does not generate Timestamp values, so give it a new random BLOB on Insert and Update.
                        string sqlCmd = @"
                            CREATE TRIGGER SetCustomerTimestampOnUpdate
                            AFTER UPDATE ON Customers
                            BEGIN
                                UPDATE Customers
                                SET RowVersion = randomblob(8)
                                WHERE rowid = NEW.rowid;
                            END;
                        ";
                        context.Database.ExecuteSqlRaw(sqlCmd);

                        sqlCmd = @"
                            CREATE TRIGGER SetCustomerTimestampOnInsert
                            AFTER INSERT ON Customers
                            BEGIN
                                UPDATE Customers
                                SET RowVersion = randomblob(8)
                                WHERE rowid = NEW.rowid;
                            END
                        ";
                        context.Database.ExecuteSqlRaw(sqlCmd);
                    }
                    else //The database is already created
                    {
                        if (UseMigrations)
                        {
                            context.Database.Migrate(); //Apply all migrations
                        }
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine(ex.GetBaseException().Message);
                }
                #endregion

                //Seed data needed for production and during development
                #region Seed Required Data
                try
                {
                    //Add some Membership Types
                    //Needed for production and during development since every Customer needs one.
                    //Discount must be between 0 and 0.5
                    if (!context.MembershipTypes.Any())
                    {
                        context.MembershipTypes.AddRange(
                         new MembershipType
                         {
                             Name = "Standard",
                             Discount = 0,
                             Description = "Pay-as-you-go rentals at regular daily rates. Basic roadside assistance included."
                         }, new MembershipType
                         {
                             Name = "Premium",
                             Discount = 0.10,
                             Description = "10% off every rental, free additional driver, and express pickup with no counter line."
                         }, new MembershipType
                         {
                             Name = "Corporate",
                             Discount = 0.15,
                             Description = "15% off business travel, monthly invoicing to the company account, and free one-way drop-offs."
                         }, new MembershipType
                         {
                             Name = "VIP",
                             Discount = 0.25,
                             Description = "25% off, guaranteed vehicle upgrade when available, priority pickup, and 24/7 dedicated support."
                         });
                        context.SaveChanges();
                    }

                    //Add some Locations (rental branches across Ontario)
                    //Needed for production and during development since every Reservation needs a pickup Location.
                    //Note: Location Name must be unique.
                    if (!context.Locations.Any())
                    {
                        context.Locations.AddRange(
                         new Location
                         {
                             Name = "Niagara Falls Downtown",
                             Address = "123 Main St",
                             City = "Niagara Falls",
                             PostalCode = "L2E 6S5",
                             Phone = "9055550101"
                         }, new Location
                         {
                             Name = "St. Catharines Fairview",
                             Address = "285 Geneva St",
                             City = "St. Catharines",
                             PostalCode = "L2N 2G1",
                             Phone = "9055550102"
                         }, new Location
                         {
                             Name = "Hamilton Mountain",
                             Address = "800 Upper James St",
                             City = "Hamilton",
                             PostalCode = "L9C 3A5",
                             Phone = "9055550103"
                         }, new Location
                         {
                             Name = "Toronto Pearson Airport",
                             Address = "100 Airport Rd",
                             City = "Mississauga",
                             PostalCode = "L5P 1B2",
                             Phone = "4165550104"
                         });
                        context.SaveChanges();
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine(ex.GetBaseException().Message);
                }
                #endregion

                //Seed meaningless data as sample data during development
                #region Seed Sample Data
                if (SeedSampleData)
                {
                    //To randomly generate data
                    Random random = new Random();

                    //Seed a few specific Employees, Customers and Reservations. We will add more with random values later,
                    //but it can be useful to know we will have some specific records in the sample data.
                    try
                    {
                        // Seed Employees first since we can't have Reservations without Employees.
                        // Note: Employee Email must be unique.
                        if (!context.Employees.Any())
                        {
                            context.Employees.AddRange(
                            new Employee
                            {
                                FirstName = "Gregory",
                                MiddleName = "A",
                                LastName = "House",
                                Phone = "9055551212",
                                Email = "ghouse@outlook.com",
                                HireDate = DateTime.Parse("2018-09-01"),
                                IsActive = true
                            },
                            new Employee
                            {
                                FirstName = "Doogie",
                                MiddleName = "R",
                                LastName = "Houser",
                                Phone = "9055551213",
                                Email = "dhouser@outlook.com",
                                HireDate = DateTime.Parse("2021-04-23"),
                                IsActive = true
                            },
                            new Employee
                            {
                                FirstName = "Charles",
                                LastName = "Xavier",
                                Phone = "9055551234",
                                Email = "cxavier@outlook.com",
                                HireDate = DateTime.Parse("2016-02-22"),
                                IsActive = true
                            });
                            context.SaveChanges();
                        }
                        // Seed Customers if there aren't any.
                        // Note: Driver License must be unique and no more than 15 characters.
                        // Customers must be at least 19 years old and DOB cannot be in the future.
                        if (!context.Customers.Any())
                        {
                            context.Customers.AddRange(
                            new Customer
                            {
                                FirstName = "Fred",
                                MiddleName = "Reginald",
                                LastName = "Flintstone",
                                DriverLicense = "F1231231234",
                                DOB = DateTime.Parse("1955-09-01"),
                                Phone = "9055551212",
                                Email = "fflintstone@outlook.com",
                                MembershipTypeID = context.MembershipTypes.FirstOrDefault(m => m.Name == "VIP").ID
                            },
                            new Customer
                            {
                                FirstName = "Wilma",
                                MiddleName = "Jane",
                                LastName = "Flintstone",
                                DriverLicense = "F1321321324",
                                DOB = DateTime.Parse("1964-04-23"),
                                Phone = "9055551212",
                                Email = "wflintstone@outlook.com",
                                MembershipTypeID = context.MembershipTypes.FirstOrDefault(m => m.Name == "Premium").ID
                            },
                            new Customer
                            {
                                FirstName = "Barney",
                                LastName = "Rubble",
                                DriverLicense = "R3213213214",
                                DOB = DateTime.Parse("1964-02-22"),
                                Phone = "9055551213",
                                Email = "brubble@outlook.com",
                                MembershipTypeID = context.MembershipTypes.FirstOrDefault(m => m.Name == "Standard").ID
                            },
                            new Customer
                            {
                                FirstName = "Jane",
                                MiddleName = "Samantha",
                                LastName = "Doe",
                                DriverLicense = "D4124124123",
                                DOB = DateTime.Parse("1990-06-15"),
                                Phone = "9055551234",
                                Email = "jdoe@outlook.com",
                                MembershipTypeID = context.MembershipTypes.FirstOrDefault(m => m.Name == "Corporate").ID
                            });
                            context.SaveChanges();
                        }
                        // Seed Reservations if there aren't any.
                        // Note: Return Date must be later than the Pickup Date and the reservation
                        // cannot be more than 30 days. The "no past Pickup Date" rule only applies
                        // to NEW Reservations created in the app, so CR-1003 is a Completed Reservation
                        // in the past. Use it to test that existing Reservations can still be edited.
                        if (!context.Reservations.Any())
                        {
                            context.Reservations.AddRange(
                            new Reservation
                            {
                                ReservationNumber = "CR-1001",
                                PickupDate = DateTime.Today.AddDays(2).AddHours(9),
                                ReturnDate = DateTime.Today.AddDays(5).AddHours(17),
                                Status = Status.Confirmed,
                                EmployeeID = context.Employees.FirstOrDefault(e => e.FirstName == "Gregory" && e.LastName == "House").ID,
                                LocationID = context.Locations.FirstOrDefault(l => l.Name == "Niagara Falls Downtown").ID
                            },
                            new Reservation
                            {
                                ReservationNumber = "CR-1002",
                                PickupDate = DateTime.Today.AddDays(5).AddHours(13),
                                ReturnDate = DateTime.Today.AddDays(12).AddHours(13),
                                Status = Status.Pending,
                                EmployeeID = context.Employees.FirstOrDefault(e => e.FirstName == "Gregory" && e.LastName == "House").ID,
                                LocationID = context.Locations.FirstOrDefault(l => l.Name == "Toronto Pearson Airport").ID
                            },
                            new Reservation
                            {
                                ReservationNumber = "CR-1003",
                                PickupDate = DateTime.Today.AddDays(-10).AddHours(10),
                                ReturnDate = DateTime.Today.AddDays(-7).AddHours(10),
                                Status = Status.Completed,
                                EmployeeID = context.Employees.FirstOrDefault(e => e.FirstName == "Doogie" && e.LastName == "Houser").ID,
                                LocationID = context.Locations.FirstOrDefault(l => l.Name == "St. Catharines Fairview").ID
                            },
                            new Reservation
                            {
                                ReservationNumber = "CR-1004",
                                PickupDate = DateTime.Today.AddDays(14).AddHours(8),
                                ReturnDate = DateTime.Today.AddDays(16).AddHours(8),
                                Status = Status.Cancelled,
                                EmployeeID = context.Employees.FirstOrDefault(e => e.FirstName == "Charles" && e.LastName == "Xavier").ID,
                                LocationID = context.Locations.FirstOrDefault(l => l.Name == "Hamilton Mountain").ID
                            });
                            context.SaveChanges();
                        }
                        // Seed Vehicles if there aren't any.
                        // Note: License Plate must be unique, Year must be 2021 to 2027
                        // and Daily Rate must be between 25 and 500.
                        if (!context.Vehicles.Any())
                        {
                            context.Vehicles.AddRange(
                            new Vehicle
                            {
                                Make = "Toyota",
                                Model = "Corolla",
                                Year = 2024,
                                LicensePlate = "CTRV 512",
                                DailyRate = 55.00
                            },
                            new Vehicle
                            {
                                Make = "Honda",
                                Model = "CR-V",
                                Year = 2023,
                                LicensePlate = "CKZX 381",
                                DailyRate = 79.00
                            },
                            new Vehicle
                            {
                                Make = "Ford",
                                Model = "Escape",
                                Year = 2025,
                                LicensePlate = "CMBD 204",
                                DailyRate = 74.00
                            },
                            new Vehicle
                            {
                                Make = "Hyundai",
                                Model = "Elantra",
                                Year = 2022,
                                LicensePlate = "CPLT 937",
                                DailyRate = 49.00
                            },
                            new Vehicle
                            {
                                Make = "Toyota",
                                Model = "RAV4",
                                Year = 2026,
                                LicensePlate = "CRXN 618",
                                DailyRate = 85.00
                            });
                            context.SaveChanges();
                        }
                        // Seed VehicleLocations (the M:M intersection) if there aren't any.
                        // This must run after both Vehicles and Locations have been seeded.
                        // Every Vehicle is at one or more Locations, and some are at more than one.
                        if (!context.VehicleLocations.Any())
                        {
                            context.VehicleLocations.AddRange(
                            new VehicleLocation
                            {
                                VehicleID = context.Vehicles.FirstOrDefault(v => v.LicensePlate == "CTRV 512").ID,
                                LocationID = context.Locations.FirstOrDefault(l => l.Name == "Niagara Falls Downtown").ID
                            },
                            new VehicleLocation
                            {
                                VehicleID = context.Vehicles.FirstOrDefault(v => v.LicensePlate == "CTRV 512").ID,
                                LocationID = context.Locations.FirstOrDefault(l => l.Name == "St. Catharines Fairview").ID
                            },
                            new VehicleLocation
                            {
                                VehicleID = context.Vehicles.FirstOrDefault(v => v.LicensePlate == "CKZX 381").ID,
                                LocationID = context.Locations.FirstOrDefault(l => l.Name == "Toronto Pearson Airport").ID
                            },
                            new VehicleLocation
                            {
                                VehicleID = context.Vehicles.FirstOrDefault(v => v.LicensePlate == "CMBD 204").ID,
                                LocationID = context.Locations.FirstOrDefault(l => l.Name == "Hamilton Mountain").ID
                            },
                            new VehicleLocation
                            {
                                VehicleID = context.Vehicles.FirstOrDefault(v => v.LicensePlate == "CMBD 204").ID,
                                LocationID = context.Locations.FirstOrDefault(l => l.Name == "Toronto Pearson Airport").ID
                            },
                            new VehicleLocation
                            {
                                VehicleID = context.Vehicles.FirstOrDefault(v => v.LicensePlate == "CPLT 937").ID,
                                LocationID = context.Locations.FirstOrDefault(l => l.Name == "Niagara Falls Downtown").ID
                            },
                            new VehicleLocation
                            {
                                VehicleID = context.Vehicles.FirstOrDefault(v => v.LicensePlate == "CRXN 618").ID,
                                LocationID = context.Locations.FirstOrDefault(l => l.Name == "Toronto Pearson Airport").ID
                            },
                            new VehicleLocation
                            {
                                VehicleID = context.Vehicles.FirstOrDefault(v => v.LicensePlate == "CRXN 618").ID,
                                LocationID = context.Locations.FirstOrDefault(l => l.Name == "Hamilton Mountain").ID
                            },
                            new VehicleLocation
                            {
                                VehicleID = context.Vehicles.FirstOrDefault(v => v.LicensePlate == "CRXN 618").ID,
                                LocationID = context.Locations.FirstOrDefault(l => l.Name == "St. Catharines Fairview").ID
                            });
                            context.SaveChanges();
                        }
                        // Seed Rentals if there aren't any.
                        // Note: Rental Number must be unique.
                        // EmployeeID is optional, so a self-service Rental leaves it null.
                        // ReturnDate is optional, so a Rental that has not been returned yet leaves it null.
                        if (!context.Rentals.Any())
                        {
                            context.Rentals.AddRange(
                            new Rental
                            {
                                RentalNumber = "RN-2001",
                                PickupDate = DateTime.Today.AddDays(-12),
                                ReturnDate = DateTime.Today.AddDays(-9),
                                CustomerID = context.Customers.FirstOrDefault(c => c.FirstName == "Fred" && c.LastName == "Flintstone").ID,
                                EmployeeID = context.Employees.FirstOrDefault(e => e.FirstName == "Gregory" && e.LastName == "House").ID
                            },
                            new Rental
                            {
                                RentalNumber = "RN-2002",
                                PickupDate = DateTime.Today.AddDays(-8),
                                ReturnDate = DateTime.Today.AddDays(-6),
                                CustomerID = context.Customers.FirstOrDefault(c => c.FirstName == "Wilma" && c.LastName == "Flintstone").ID,
                                EmployeeID = null //Self-service Rental
                            },
                            new Rental
                            {
                                RentalNumber = "RN-2003",
                                PickupDate = DateTime.Today.AddDays(-5),
                                ReturnDate = DateTime.Today.AddDays(-2),
                                CustomerID = context.Customers.FirstOrDefault(c => c.FirstName == "Barney" && c.LastName == "Rubble").ID,
                                EmployeeID = context.Employees.FirstOrDefault(e => e.FirstName == "Doogie" && e.LastName == "Houser").ID
                            },
                            new Rental
                            {
                                RentalNumber = "RN-2004",
                                PickupDate = DateTime.Today.AddDays(-3),
                                ReturnDate = null, //Not returned yet
                                CustomerID = context.Customers.FirstOrDefault(c => c.FirstName == "Jane" && c.LastName == "Doe").ID,
                                EmployeeID = context.Employees.FirstOrDefault(e => e.FirstName == "Charles" && e.LastName == "Xavier").ID
                            },
                            new Rental
                            {
                                RentalNumber = "RN-2005",
                                PickupDate = DateTime.Today.AddDays(-1),
                                ReturnDate = null, //Not returned yet
                                CustomerID = context.Customers.FirstOrDefault(c => c.FirstName == "Fred" && c.LastName == "Flintstone").ID,
                                EmployeeID = null //Self-service Rental
                            });
                            context.SaveChanges();
                        }

                        // Seed RentalVehicles (the M:M intersection) if there aren't any.
                        // This must run after both Rentals and Vehicles have been seeded.
                        // Every Rental has at least one Vehicle, RN-2003 and RN-2005 have two,
                        // and some Vehicles (CTRV 512 and CPLT 937) have been used in more than one Rental.
                        if (!context.RentalVehicles.Any())
                        {
                            context.RentalVehicles.AddRange(
                            new RentalVehicle
                            {
                                RentalID = context.Rentals.FirstOrDefault(r => r.RentalNumber == "RN-2001").ID,
                                VehicleID = context.Vehicles.FirstOrDefault(v => v.LicensePlate == "CTRV 512").ID
                            },
                            new RentalVehicle
                            {
                                RentalID = context.Rentals.FirstOrDefault(r => r.RentalNumber == "RN-2002").ID,
                                VehicleID = context.Vehicles.FirstOrDefault(v => v.LicensePlate == "CKZX 381").ID
                            },
                            new RentalVehicle
                            {
                                RentalID = context.Rentals.FirstOrDefault(r => r.RentalNumber == "RN-2003").ID,
                                VehicleID = context.Vehicles.FirstOrDefault(v => v.LicensePlate == "CMBD 204").ID
                            },
                            new RentalVehicle
                            {
                                RentalID = context.Rentals.FirstOrDefault(r => r.RentalNumber == "RN-2003").ID,
                                VehicleID = context.Vehicles.FirstOrDefault(v => v.LicensePlate == "CPLT 937").ID
                            },
                            new RentalVehicle
                            {
                                RentalID = context.Rentals.FirstOrDefault(r => r.RentalNumber == "RN-2004").ID,
                                VehicleID = context.Vehicles.FirstOrDefault(v => v.LicensePlate == "CRXN 618").ID
                            },
                            new RentalVehicle
                            {
                                RentalID = context.Rentals.FirstOrDefault(r => r.RentalNumber == "RN-2005").ID,
                                VehicleID = context.Vehicles.FirstOrDefault(v => v.LicensePlate == "CTRV 512").ID
                            },
                            new RentalVehicle
                            {
                                RentalID = context.Rentals.FirstOrDefault(r => r.RentalNumber == "RN-2005").ID,
                                VehicleID = context.Vehicles.FirstOrDefault(v => v.LicensePlate == "CPLT 937").ID
                            });
                            context.SaveChanges();
                        }

                        //Now we can seed a few CustomerReservations because we already have a
                        //few Customers and Reservations.  Be careful that you choose ones that exist!
                        //CR-1001 has two Customers (main driver and an additional driver)
                        //and Fred Flintstone has two Reservations.
                        if (!context.CustomerReservations.Any())
                        {
                            context.CustomerReservations.AddRange(
                            new CustomerReservation
                            {
                                CustomerID = context.Customers.FirstOrDefault(c => c.FirstName == "Fred" && c.LastName == "Flintstone").ID,
                                ReservationID = context.Reservations.FirstOrDefault(r => r.ReservationNumber == "CR-1001").ID
                            },
                            new CustomerReservation
                            {
                                CustomerID = context.Customers.FirstOrDefault(c => c.FirstName == "Wilma" && c.LastName == "Flintstone").ID,
                                ReservationID = context.Reservations.FirstOrDefault(r => r.ReservationNumber == "CR-1001").ID
                            },
                            new CustomerReservation
                            {
                                CustomerID = context.Customers.FirstOrDefault(c => c.FirstName == "Fred" && c.LastName == "Flintstone").ID,
                                ReservationID = context.Reservations.FirstOrDefault(r => r.ReservationNumber == "CR-1002").ID
                            },
                            new CustomerReservation
                            {
                                CustomerID = context.Customers.FirstOrDefault(c => c.FirstName == "Barney" && c.LastName == "Rubble").ID,
                                ReservationID = context.Reservations.FirstOrDefault(r => r.ReservationNumber == "CR-1003").ID
                            },
                            new CustomerReservation
                            {
                                CustomerID = context.Customers.FirstOrDefault(c => c.FirstName == "Jane" && c.LastName == "Doe").ID,
                                ReservationID = context.Reservations.FirstOrDefault(r => r.ReservationNumber == "CR-1004").ID
                            });
                            context.SaveChanges();
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine(ex.GetBaseException().Message);
                    }

                    //Add more data using random values
                    try
                    {
                        //Add more Employees
                        if (context.Employees.Count() < 4)//Don't add a second time
                        {
                            string[] firstNames = new string[] { "Woodstock", "Violet", "Charlie", "Lucy", "Linus", "Franklin", "Marcie", "Schroeder" };
                            string[] lastNames = new string[] { "Hightower", "Broomspun", "Jones" };
                            int counter = 1; //Used to make every fourth Employee Inactive

                            //Loop through names and add more
                            foreach (string lastName in lastNames)
                            {
                                foreach (string firstname in firstNames)
                                {
                                    //Construct some details
                                    Employee a = new Employee()
                                    {
                                        FirstName = firstname,
                                        LastName = lastName,
                                        //Take second character of the last name and make it the middle name
                                        MiddleName = lastName[1].ToString().ToUpper(),
                                        Phone = random.Next(200, 999).ToString() + random.Next(2000000, 9999999).ToString(),
                                        //Email must be unique.  Every first/last name combination is different.
                                        Email = (firstname + "." + lastName + "@outlook.com").ToLower(),
                                        HireDate = DateTime.Today.AddDays(-random.Next(30, 5000)),
                                        //Every fourth Employee no longer works here so we can test the Active/Inactive filter
                                        IsActive = (counter % 4 != 0)
                                    };
                                    counter++;
                                    context.Employees.Add(a);
                                }
                            }
                            context.SaveChanges();
                        }

                        //So we can generate random data, create collections of the primary keys
                        //Note: only Active Employees are assigned to the random Reservations.
                        int[] employeeIDs = context.Employees.Where(a => a.IsActive).Select(a => a.ID).ToArray();
                        int employeeIDCount = employeeIDs.Length;
                        int[] membershipTypeIDs = context.MembershipTypes.Select(a => a.ID).ToArray();
                        int membershipTypeIDCount = membershipTypeIDs.Length;
                        int[] locationIDs = context.Locations.Select(a => a.ID).ToArray();
                        int locationIDCount = locationIDs.Length;

                        //Add more Customers.  Now it gets more interesting because we have Foreign Keys to worry about
                        //and more complicated property values to generate
                        if (context.Customers.Count() < 5)
                        {
                            string[] firstNames = new string[] { "Lyric", "Antoinette", "Kendal", "Vivian", "Ruth", "Jamison", "Emilia", "Natalee", "Yadiel", "Jakayla", "Lukas", "Moses", "Kyler", "Karla", "Chanel", "Tyler", "Camilla", "Quintin", "Braden", "Clarence" };
                            string[] lastNames = new string[] { "Watts", "Randall", "Arias", "Weber", "Stone", "Carlson", "Robles", "Frederick", "Parker", "Morris", "Soto", "Bruce", "Orozco", "Boyer", "Burns", "Cobb", "Blankenship", "Houston", "Estes", "Atkins", "Miranda", "Zuniga", "Ward", "Mayo", "Costa", "Reeves", "Anthony", "Cook", "Krueger", "Crane", "Hale", "Little", "Henderson", "Bishop" };
                            int firstNameCount = firstNames.Length;

                            // Birthdate for randomly produced Customers
                            // We will subtract a random number of days from the date they turned 19
                            // so every Customer is at least 19 years old.
                            DateTime startDOB = DateTime.Today.AddYears(-19);

                            foreach (string lastName in lastNames)
                            {
                                //Choose a random HashSet of 5 (Unique) first names
                                HashSet<string> selectedFirstNames = new HashSet<string>();
                                while (selectedFirstNames.Count() < 5)
                                {
                                    selectedFirstNames.Add(firstNames[random.Next(firstNameCount)]);
                                }

                                foreach (string firstName in selectedFirstNames)
                                {
                                    //Construct some Customer details
                                    Customer customer = new Customer()
                                    {
                                        FirstName = firstName,
                                        LastName = lastName,
                                        MiddleName = lastName[1].ToString().ToUpper(),
                                        //First letter of the last name followed by 10 digits
                                        DriverLicense = lastName[0].ToString() + random.Next(2, 9).ToString() + random.Next(213214131, 989898989).ToString(),
                                        Email = (firstName.Substring(0, 2) + lastName + random.Next(11, 111).ToString() + "@outlook.com").ToLower(),
                                        Phone = random.Next(200, 999).ToString() + random.Next(2000000, 9999999).ToString(),
                                        DOB = startDOB.AddDays(-random.Next(60, 20000)),
                                        MembershipTypeID = membershipTypeIDs[random.Next(membershipTypeIDCount)]
                                    };
                                    context.Customers.Add(customer);
                                    try
                                    {
                                        //Could be a duplicate Driver License
                                        context.SaveChanges();
                                    }
                                    catch (Exception)
                                    {
                                        //Failed so remove it and go on to the next.
                                        //If you don't remove it from the context it will keep trying to save it each time you
                                        //call .SaveChanges() the the save process will stop and prevent any other records in the que from getting saved.
                                        context.Customers.Remove(customer);
                                    }
                                }
                            }
                        }

                        //Add more Reservations
                        if (context.Reservations.Count() < 5)
                        {
                            int counter = 1005; //Used to give each Reservation its own number

                            //Statuses we can use for future Reservations
                            //(Completed is skipped because it would need a Pickup Date in the past)
                            Status[] statuses = new Status[] { Status.Pending, Status.Confirmed, Status.Cancelled };

                            for (int i = 1; i <= 50; i++)
                            {
                                // Pickup 2 to 90 days from today at a random hour from 8:00 AM to 6:00 PM
                                DateTime pickup = DateTime.Today.AddDays(random.Next(2, 91)).AddHours(random.Next(8, 19));

                                //Construct some Reservation details
                                Reservation reservation = new Reservation()
                                {
                                    ReservationNumber = "CR-" + counter.ToString(),
                                    PickupDate = pickup,
                                    // Return 1 to 29 days after pickup so it is never more than 30 days
                                    ReturnDate = pickup.AddDays(random.Next(1, 30)),
                                    Status = statuses[random.Next(statuses.Length)],
                                    EmployeeID = employeeIDs[random.Next(employeeIDCount)],
                                    LocationID = locationIDs[random.Next(locationIDCount)]
                                };
                                counter++;
                                context.Reservations.Add(reservation);
                                try
                                {
                                    //Could be a duplicate Reservation Number
                                    context.SaveChanges();
                                }
                                catch (Exception)
                                {
                                    //Failed so remove it and go on to the next.
                                    context.Reservations.Remove(reservation);
                                }
                            }
                            //Since we didn't guarantee that every Active Employee had at least one Reservation assigned, let's remove
                            //Active Employees without any Reservations.  We could do this other ways, but it gives a chance to show how to execute raw SQL through our DbContext.
                            //Note: Employees who assisted with a Rental are kept, since Employee to Rental does not allow Cascade Delete.
                            //Inactive Employees are kept so we can test the Active/Inactive filter and deleting an Employee with no Reservations.
                            string cmd = "DELETE FROM Employees WHERE IsActive = 1 " +
                                "AND NOT EXISTS(SELECT 1 FROM Reservations WHERE Employees.ID = Reservations.EmployeeID) " +
                                "AND NOT EXISTS(SELECT 1 FROM Rentals WHERE Employees.ID = Rentals.EmployeeID)";
                            context.Database.ExecuteSqlRaw(cmd);
                        }

                        //Add more Vehicles so we have enough to test filtering, sorting and paging
                        if (context.Vehicles.Count() < 6)
                        {
                            //The Make and Model at the same position go together, e.g. Toyota Camry
                            string[] makes = { "Toyota", "Toyota", "Honda", "Honda", "Hyundai", "Kia", "Ford", "Ford", "Nissan",
                            "Chrysler", "Mercedes-Benz", "BMW", "Audi", "Lexus" };
                            string[] models = { "Corolla", "Camry", "Civic", "CR-V", "Tucson", "Forte", "Escape", "F-150", "Rogue",
                            "Pacifica", "E-Class", "5 Series", "A6", "ES" };

                            //Letters for Ontario style License Plates (no C, so they never match the five Vehicles above)
                            string letters = "ABDEFGHJKLMNPRSTVWXYZ";
                            int plateNumber = 101; //Goes up by one for each Vehicle, so every License Plate is unique

                            for (int i = 0; i < 45; i++)
                            {
                                int m = random.Next(makes.Length); //Pick a random Make and Model

                                //Four random letters, a space and the plate number, e.g. KRTV 101
                                string plate = "";
                                for (int j = 0; j < 4; j++)
                                {
                                    plate += letters[random.Next(letters.Length)];
                                }
                                plate += " " + plateNumber;
                                plateNumber++;

                                context.Vehicles.Add(new Vehicle
                                {
                                    Make = makes[m],
                                    Model = models[m],
                                    Year = random.Next(2021, 2028),   //2021 to 2027
                                    LicensePlate = plate,
                                    DailyRate = random.Next(39, 200)  //$39 to $199
                                });
                            }
                            context.SaveChanges();
                        }

                        //VehicleLocations - the Intersection
                        //Make sure every Vehicle is available at one or more Locations.
                        //Find the Vehicles that do not have any Locations yet
                        //and add 1 to 3 random Locations to each one.
                        int[] vehicleIDs = context.Vehicles
                            .Where(v => !v.VehicleLocations.Any())
                            .Select(v => v.ID).ToArray();

                        foreach (int i in vehicleIDs)
                        {
                            int howMany = random.Next(1, Math.Min(4, locationIDCount + 1));//Add 1 to 3 Locations
                            //Use a HashSet so we never add the same Location to a Vehicle twice
                            //(that would violate the composite primary key of VehicleLocation)
                            HashSet<int> selectedLocationIDs = new HashSet<int>();
                            while (selectedLocationIDs.Count() < howMany)
                            {
                                selectedLocationIDs.Add(locationIDs[random.Next(locationIDCount)]);
                            }
                            foreach (int locationID in selectedLocationIDs)
                            {
                                VehicleLocation vl = new VehicleLocation()
                                {
                                    VehicleID = i,
                                    LocationID = locationID
                                };
                                context.VehicleLocations.Add(vl);
                            }
                        }
                        context.SaveChanges();

                        //Add more Rentals so the Customer Rentals Master/Detail page has
                        //enough data to test sorting, filtering and paging.
                        //Our business partners (Corporate and VIP Customers) rent every week,
                        //so they get a long rental history, and some of their vehicles are still out.
                        //Other Customers only rent once in a while.
                        if (context.Rentals.Count() < 6)//Don't add a second time
                        {
                            int counter = 2006; //RN-2001 to RN-2005 were added above

                            //Get the keys again because some Employees were deleted above.
                            //Only Active Employees are assigned to new Rentals.
                            int[] rentalEmployeeIDs = context.Employees.Where(e => e.IsActive).Select(e => e.ID).ToArray();
                            int[] allVehicleIDs = context.Vehicles.Select(v => v.ID).ToArray();

                            //Fred Flintstone (VIP) and Jane Doe (Corporate) are always in the sample data,
                            //so they get the longest history.
                            int[] featuredCustomerIDs = context.Customers
                                .Where(c => (c.FirstName == "Fred" && c.LastName == "Flintstone")
                                    || (c.FirstName == "Jane" && c.LastName == "Doe"))
                                .Select(c => c.ID).ToArray();
                            int[] businessCustomerIDs = context.Customers
                                .Where(c => c.MembershipType!.Name == "Corporate" || c.MembershipType!.Name == "VIP")
                                .Select(c => c.ID).ToArray();
                            int[] otherCustomerIDs = context.Customers
                                .Where(c => c.MembershipType!.Name != "Corporate" && c.MembershipType!.Name != "VIP")
                                .Select(c => c.ID).ToArray();

                            //Local function to build one Rental with 1 to maxVehicles random Vehicles
                            Rental NewRental(int customerID, DateTime pickup, DateTime? returned, int maxVehicles)
                            {
                                Rental rental = new Rental()
                                {
                                    RentalNumber = "RN-" + counter.ToString(),
                                    PickupDate = pickup,
                                    ReturnDate = returned,
                                    CustomerID = customerID,
                                    //About one in four Rentals is Self-Service (no Employee)
                                    EmployeeID = (random.Next(4) == 0 || rentalEmployeeIDs.Length == 0) ? null
                                        : rentalEmployeeIDs[random.Next(rentalEmployeeIDs.Length)]
                                };
                                counter++;

                                //Use a HashSet so we never add the same Vehicle twice
                                //(that would violate the composite primary key of RentalVehicle)
                                int howMany = random.Next(1, maxVehicles + 1);
                                HashSet<int> selectedVehicleIDs = new HashSet<int>();
                                while (selectedVehicleIDs.Count < howMany)
                                {
                                    selectedVehicleIDs.Add(allVehicleIDs[random.Next(allVehicleIDs.Length)]);
                                }
                                foreach (int vehicleID in selectedVehicleIDs)
                                {
                                    rental.RentalVehicles.Add(new RentalVehicle { VehicleID = vehicleID });
                                }
                                return rental;
                            }

                            //Local function to add a rental history for one Customer
                            void AddRentalHistory(int customerID, int returnedCount, int outCount, int maxVehicles)
                            {
                                //Returned Rentals: picked up 8 to 730 days ago and kept 1 to 7 days
                                for (int i = 0; i < returnedCount; i++)
                                {
                                    DateTime pickup = DateTime.Today.AddDays(-random.Next(8, 731));
                                    context.Rentals.Add(NewRental(customerID, pickup, pickup.AddDays(random.Next(1, 8)), maxVehicles));
                                }
                                //Rentals that are still out: picked up in the last week, no Return Date yet
                                for (int i = 0; i < outCount; i++)
                                {
                                    DateTime pickup = DateTime.Today.AddDays(-random.Next(0, 7));
                                    context.Rentals.Add(NewRental(customerID, pickup, null, maxVehicles));
                                }
                            }

                            if (allVehicleIDs.Length > 0)
                            {
                                foreach (int customerID in businessCustomerIDs)
                                {
                                    if (featuredCustomerIDs.Contains(customerID))
                                    {
                                        AddRentalHistory(customerID, 28, 2, 3);
                                    }
                                    else
                                    {
                                        AddRentalHistory(customerID, random.Next(6, 16), random.Next(0, 3), 3);
                                    }
                                }
                                foreach (int customerID in otherCustomerIDs)
                                {
                                    AddRentalHistory(customerID, random.Next(0, 4), random.Next(0, 4) == 0 ? 1 : 0, 1);
                                }
                                context.SaveChanges();
                            }
                        }

                        //CustomerReservations - the Intersection
                        //Make sure every Reservation has at least one Customer.
                        //Find the Reservations that do not have any Customers yet
                        //and add 1 to 3 random Customers to each one.
                        int[] customerIDs = context.Customers.Select(c => c.ID).ToArray();
                        int customerIDCount = customerIDs.Length;
                        int[] reservationIDs = context.Reservations
                            .Where(r => !r.CustomerReservations.Any())
                            .Select(r => r.ID).ToArray();

                        foreach (int i in reservationIDs)
                        {
                            int howMany = random.Next(1, 4);//Add 1 to 3 Customers
                            //Use a HashSet so we never add the same Customer to a Reservation twice
                            //(that would violate the composite primary key of CustomerReservation)
                            HashSet<int> selectedCustomerIDs = new HashSet<int>();
                            while (selectedCustomerIDs.Count() < howMany)
                            {
                                selectedCustomerIDs.Add(customerIDs[random.Next(customerIDCount)]);
                            }
                            foreach (int customerID in selectedCustomerIDs)
                            {
                                CustomerReservation cr = new CustomerReservation()
                                {
                                    CustomerID = customerID,
                                    ReservationID = i
                                };
                                context.CustomerReservations.Add(cr);
                            }
                        }
                        context.SaveChanges();
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine(ex.GetBaseException().Message);
                    }
                }

                #endregion

            }
        }
    }
}
