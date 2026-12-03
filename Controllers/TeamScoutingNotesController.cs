using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NFLPredictions.Data;
using NFLPredictions.Models;

namespace NFLPredictions.Controllers
{
    // Only signed-in users can manage scouting notes.
    [Authorize]
    public class TeamScoutingNotesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public TeamScoutingNotesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Show all notes owned by the signed-in user.
        // An optional team ID filters the list to one team.
        public async Task<IActionResult> Index(int? teamId)
        {
            var notes = await OwnedNotes()
                .AsNoTracking()
                .Include(item => item.Team)
                .Where(item => !teamId.HasValue || item.TeamId == teamId.Value)
                .OrderByDescending(item => item.UpdatedAt)
                .ToListAsync();

            return View(notes);
        }

        // Show one note, only if the signed-in user owns it.
        public async Task<IActionResult> Details(int id)
        {
            var scoutingNote = await OwnedNotes()
                .AsNoTracking()
                .Include(item => item.Team)
                .FirstOrDefaultAsync(item => item.Id == id);

            if (scoutingNote == null)
            {
                return NotFound();
            }

            return View(scoutingNote);
        }

        // Display the form for creating a note.
        [HttpGet]
        public async Task<IActionResult> Create(int? teamId)
        {
            await LoadTeamsAsync(teamId);

            return View(new TeamScoutingNote
            {
                TeamId = teamId ?? 0
            });
        }

        // Save a new note and assign its owner from the signed-in account.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("TeamId,Title,Note")] TeamScoutingNote form)
        {
            // The server sets the owner; the form does not provide UserId.
            form.UserId = CurrentUserId;
            ModelState.Remove(nameof(form.UserId));

            // Verify that the selected team exists in this database.
            bool teamExists = await _context.Teams
                .AnyAsync(team => team.Id == form.TeamId);

            if (!teamExists)
            {
                ModelState.AddModelError(
                    nameof(form.TeamId),
                    $"Submitted team ID {form.TeamId} was not found in this database.");
            }

            // Return the form with its team list if any values are invalid.
            if (!ModelState.IsValid)
            {
                await LoadTeamsAsync(form.TeamId);
                return View(form);
            }

            form.CreatedAt = DateTime.UtcNow;
            form.UpdatedAt = DateTime.UtcNow;

            _context.TeamScoutingNotes.Add(form);
            await _context.SaveChangesAsync();

            TempData["ScoutingNoteMessage"] = "Scouting note created.";

            return RedirectToAction(
                nameof(Index),
                new { teamId = form.TeamId });
        }

        // Display the edit form for a note owned by the signed-in user.
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var scoutingNote = await OwnedNotes()
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.Id == id);

            if (scoutingNote == null)
            {
                return NotFound();
            }

            await LoadTeamsAsync(scoutingNote.TeamId);
            return View(scoutingNote);
        }

        // Update a note while keeping its owner and creation date unchanged.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("Id,TeamId,Title,Note")] TeamScoutingNote submittedNote)
        {
            if (id != submittedNote.Id)
            {
                return NotFound();
            }

            var existingNote = await OwnedNotes()
                .FirstOrDefaultAsync(item => item.Id == id);

            if (existingNote == null)
            {
                return NotFound();
            }

            // UserId is managed by the server, not by the submitted form.
            submittedNote.UserId = CurrentUserId;
            ModelState.Remove(nameof(submittedNote.UserId));

            // Confirm that the newly selected team exists.
            bool teamExists = await _context.Teams
                .AnyAsync(team => team.Id == submittedNote.TeamId);

            if (!teamExists)
            {
                ModelState.AddModelError(
                    nameof(submittedNote.TeamId),
                    $"Submitted team ID {submittedNote.TeamId} was not found in this database.");
            }

            if (!ModelState.IsValid)
            {
                await LoadTeamsAsync(submittedNote.TeamId);
                return View(submittedNote);
            }

            existingNote.TeamId = submittedNote.TeamId;
            existingNote.Title = submittedNote.Title;
            existingNote.Note = submittedNote.Note;
            existingNote.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            TempData["ScoutingNoteMessage"] = "Scouting note updated.";

            return RedirectToAction(
                nameof(Index),
                new { teamId = existingNote.TeamId });
        }

        // Display the delete confirmation for an owned note.
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var scoutingNote = await OwnedNotes()
                .AsNoTracking()
                .Include(item => item.Team)
                .FirstOrDefaultAsync(item => item.Id == id);

            if (scoutingNote == null)
            {
                return NotFound();
            }

            return View(scoutingNote);
        }

        // Delete a note only if it belongs to the signed-in user.
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var scoutingNote = await OwnedNotes()
                .FirstOrDefaultAsync(item => item.Id == id);

            if (scoutingNote == null)
            {
                return NotFound();
            }

            int teamId = scoutingNote.TeamId;

            _context.TeamScoutingNotes.Remove(scoutingNote);
            await _context.SaveChangesAsync();

            TempData["ScoutingNoteMessage"] = "Scouting note deleted.";

            return RedirectToAction(
                nameof(Index),
                new { teamId });
        }

        // Limit every note query to the current user's notes.
        private IQueryable<TeamScoutingNote> OwnedNotes()
        {
            return _context.TeamScoutingNotes
                .Where(item => item.UserId == CurrentUserId);
        }

        // Load teams for the dropdown and select the requested team.
        private async Task LoadTeamsAsync(int? selectedTeamId = null)
        {
            var teams = await _context.Teams
                .AsNoTracking()
                .OrderBy(team => team.Name)
                .ToListAsync();

            ViewBag.Teams = new SelectList(
                teams,
                nameof(Team.Id),
                nameof(Team.Name),
                selectedTeamId);
        }

        // Get the signed-in user's Identity ID.
        private string CurrentUserId =>
            User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException(
                "The signed-in account has no user identifier.");
    }
}