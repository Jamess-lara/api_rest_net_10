using EmployeeAdminPortal.Data;
using EmployeeAdminPortal.Models;
using EmployeeAdminPortal.Models.Entities;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EmployeeAdminPortal.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class EmployeesController : ControllerBase
    {
        private readonly AplicationDbContext dbContext;
        private readonly ILogger<EmployeesController> logger;

        public EmployeesController(AplicationDbContext dbContext, ILogger<EmployeesController> logger)
        {
            this.dbContext = dbContext;
            this.logger = logger;
        }

        /// <summary>
        /// Get all employees
        /// </summary>
        /// <returns>List of employees</returns>
        /// <response code="200">Returns the list of employees</response>
        /// <response code="500">If there was an internal server error</response>
        [HttpGet]
        [ProducesResponseType(typeof(List<Employee>), 200)]
        [ProducesResponseType(500)]
        [Route("List")]
        public async Task<IActionResult> GetAllEmployees()
        {
            try
            {
                // Check if database is available
                if (!await IsDatabaseAvailable())
                {
                    logger.LogWarning("Database is not available. Returning empty list.");
                    return Ok(new List<Employee>());
                }

                var allEmployees = await dbContext.Employees
                    .Where(e => !e.IsDeleted)
                    .ToListAsync();
                
                logger.LogInformation($"Retrieved {allEmployees.Count} employees");
                return Ok(allEmployees);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error retrieving employees");
                return StatusCode(500, new { 
                    message = "Error retrieving employees", 
                    error = ex.Message,
                    timestamp = DateTime.UtcNow 
                });
            }
        }

        /// <summary>
        /// Get employee by ID
        /// </summary>
        /// <param name="id">Employee ID</param>
        /// <returns>Employee details</returns>
        /// <response code="200">Returns the employee</response>
        /// <response code="404">If the employee is not found</response>
        /// <response code="500">If there was an internal server error</response>
        [HttpGet("{id}")]
        [ProducesResponseType(typeof(Employee), 200)]
        [ProducesResponseType(404)]
        [ProducesResponseType(500)]
        public async Task<IActionResult> GetEmployee(Guid id)
        {
            try
            {
                if (!await IsDatabaseAvailable())
                {
                    return StatusCode(503, new { message = "Database service unavailable" });
                }

                var employee = await dbContext.Employees
                    .FirstOrDefaultAsync(e => e.Id == id && !e.IsDeleted);
                
                if (employee == null)
                {
                    logger.LogWarning($"Employee with ID {id} not found");
                    return NotFound(new { message = "Employee not found", id });
                }

                logger.LogInformation($"Retrieved employee with ID {id}");
                return Ok(employee);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, $"Error retrieving employee with ID {id}");
                return StatusCode(500, new { 
                    message = "Error retrieving employee", 
                    error = ex.Message,
                    id,
                    timestamp = DateTime.UtcNow 
                });
            }
        }

        [HttpPost]
        [Route("Create")]
        public IActionResult AddEmployee(AddEmployeeDto addEmployeeDto) 
        {
            var employeeEntity = new Employee()
            {
                Name = addEmployeeDto.Name,
                Email = addEmployeeDto.Email,
                Phone = addEmployeeDto.Phone,
                Salary = addEmployeeDto.Salary,
                CreatedAt = DateTime.UtcNow,
                
            };

            dbContext.Employees.Add(employeeEntity);
            dbContext.SaveChanges();

            return Ok(addEmployeeDto);
        }
        [HttpPut]
        public async Task<IActionResult> UpdateEmployee(Guid id, AddEmployeeDto addEmployeeDto)
        {
            var employee = await dbContext.Employees
                .FirstOrDefaultAsync(e => e.Id == id && !e.IsDeleted);
            if (employee == null)
            {
                logger.LogWarning($"Employee with ID {id} not found");
                return NotFound(new { message = "Employee not found", id });
            }
            employee.Name = addEmployeeDto.Name;
            employee.Email = addEmployeeDto.Email;
            employee.Phone = addEmployeeDto.Phone;
            employee.Salary = addEmployeeDto.Salary;
            employee.UpdatedAt = DateTime.UtcNow;
            dbContext.Employees.Update(employee);
            dbContext.SaveChanges();
            return Ok(employee);
        }

        [HttpDelete]
        [Route("{id:guid}")]
        public IActionResult DeleteEmployee(Guid id)
        {
            var employee = dbContext.Employees.Find(id);

            if (employee is null)
            {
                return NotFound();
            }

            employee.IsDeleted = true;
            employee.UpdatedAt = DateTime.UtcNow;
            dbContext.Employees.Update(employee);

            dbContext.SaveChanges(); 
            
            return Ok();
        }

        /// <summary>
        /// Check if database is available
        /// </summary>
        /// <returns>True if database is reachable</returns>
        private async Task<bool> IsDatabaseAvailable()
        {
            try
            {
                await dbContext.Database.CanConnectAsync();
                return true;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Database connection check failed");
                return false;
            }
             
        }
    }
}
