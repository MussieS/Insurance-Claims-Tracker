using CustomerService.Data;
using CustomerService.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CustomerService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CustomersController(CustomerDbContext database) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Customer>>> GetCustomers()
    {
        return await database.Customers
            .AsNoTracking()
            .ToListAsync();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Customer>> GetCustomer(int id)
    {
        var customer = await database.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(customer => customer.Id == id);

        return customer is null ? NotFound() : customer;
    }

    [HttpPost]
    public async Task<ActionResult<Customer>> CreateCustomer(Customer customer)
    {
        database.Customers.Add(customer);
        await database.SaveChangesAsync();

        return CreatedAtAction(nameof(GetCustomer), new { id = customer.Id }, customer);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateCustomer(int id, Customer customer)
    {
        if (id != customer.Id)
        {
            return BadRequest("The customer ID in the URL must match the ID in the request body.");
        }

        if (!await database.Customers.AnyAsync(existing => existing.Id == id))
        {
            return NotFound();
        }

        database.Entry(customer).State = EntityState.Modified;
        await database.SaveChangesAsync();

        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteCustomer(int id)
    {
        var customer = await database.Customers.FindAsync(id);
        if (customer is null)
        {
            return NotFound();
        }

        database.Customers.Remove(customer);
        await database.SaveChangesAsync();

        return NoContent();
    }
}
