using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using InventoryMvcApp.Data;
using InventoryMvcApp.Models;

namespace InventoryMvcApp.Controllers
{
    public class BorrowRecordsController : Controller
    {
        private readonly InventoryDbContext _context;
        public BorrowRecordsController(InventoryDbContext context) => _context = context;

        public async Task<IActionResult> Index()
        {
            var records = _context.BorrowRecords
                .Include(b => b.Borrower)
                .Include(b => b.Equipment);
            return View(await records.ToListAsync());
        }

        public async Task<IActionResult> Create()
        {
            ViewBag.BorrowerId = new SelectList(await _context.Borrowers.ToListAsync(), "Id", "FullName");
            ViewBag.EquipmentId = new SelectList(await _context.Equipments.ToListAsync(), "Id", "ItemName");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(BorrowRecord borrowRecord)
        {
            var equipment = await _context.Equipments.FindAsync(borrowRecord.EquipmentId);

            if (equipment == null)
            {
                ModelState.AddModelError("EquipmentId", "Selected equipment not found.");
            }
            else if (!equipment.IsOperational)
            {
                ModelState.AddModelError("", $"Cannot borrow '{equipment.ItemName}' because it is marked Under Repair (not operational).");
            }
            else if (equipment.AvailableStock < borrowRecord.Quantity)
            {
                ModelState.AddModelError("Quantity", $"Insufficient stock. Only {equipment.AvailableStock} unit(s) available.");
            }

            if (ModelState.IsValid && equipment != null)
            {
                equipment.AvailableStock -= borrowRecord.Quantity;
                borrowRecord.IsReturned = false;
                _context.Add(borrowRecord);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            ViewBag.BorrowerId = new SelectList(await _context.Borrowers.ToListAsync(), "Id", "FullName", borrowRecord.BorrowerId);
            ViewBag.EquipmentId = new SelectList(await _context.Equipments.ToListAsync(), "Id", "ItemName", borrowRecord.EquipmentId);
            return View(borrowRecord);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReturnItem(int id)
        {
            var record = await _context.BorrowRecords
                .Include(b => b.Equipment)
                .FirstOrDefaultAsync(b => b.Id == id);

            if (record != null && !record.IsReturned)
            {
                record.IsReturned = true;
                if (record.Equipment != null)
                {
                    record.Equipment.AvailableStock += record.Quantity;
                }
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var record = await _context.BorrowRecords
                .Include(b => b.Borrower)
                .Include(b => b.Equipment)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (record == null) return NotFound();
            return View(record);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var record = await _context.BorrowRecords.Include(b => b.Equipment).FirstOrDefaultAsync(b => b.Id == id);
            if (record != null)
            {
                if (!record.IsReturned && record.Equipment != null)
                {
                    record.Equipment.AvailableStock += record.Quantity;
                }
                _context.BorrowRecords.Remove(record);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
