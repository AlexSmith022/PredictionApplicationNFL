using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NFLPredictions.Data;
using NFLPredictions.Models;

namespace NFLPredictions.Controllers
{
    /// <summary>Displays and manages private team notes for the signed-in account.</summary>
    [Authorize]
    public class TeamScoutingNotesController : Controller
    {
        private readonly ApplicationDbContext _context;

        /// <summary>Uses the database for accounts' scouting notes.</summary>
        /// <param name="context">The database context used by this component.</param>
        public TeamScoutingNotesController(ApplicationDbContext context)
        {
            _context = context;
        }

        /// <summary>Show all notes owned by the signed-in user. An optional team ID filters the list to one team.</summary>
        /// <param name="teamId">The database ID of the selected team.</param>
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

        /// <summary>Show one note, only if the signed-in user owns it.</summary>
        /// <param name="id">The scouting note's database ID.</param>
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

        /// <summary>Display the form for creating a note.</summary>
        /// <param name="teamId">The database ID of the selected team.</param>
        [HttpGet]
        public async Task<IActionResult> Create(int? teamId)
        {
            await LoadTeamsAsync(teamId);

            return View(new TeamScoutingNote
            {
                TeamId = teamId ?? 0
            });
        }

        /// <summary>Save a new note and assign its owner from the signed-in account.</summary>
        /// <param name="form">The team, title, and text submitted by the note form.</param>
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

        /// <summary>Display the edit form for a note owned by the signed-in user.</summary>
        /// <param name="id">The scouting note's database ID.</param>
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

        /// <summary>Update a note while keeping its owner and creation date unchanged.</summary>
        /// <param name="id">The scouting note's database ID.</param>
        /// <param name="submittedNote">The team, title, and text submitted by the note form.</param>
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

        /// <summary>Display the delete confirmation for an owned note.</summary>
        /// <param name="id">The scouting note's database ID.</param>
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

        /// <summary>Delete a note only if it belongs to the signed-in user.</summary>
        /// <param name="id">The scouting note's database ID.</param>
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

        /// <summary>Limit every note query to the current user's notes.</summary>
        private IQueryable<TeamScoutingNote> OwnedNotes()
        {
            return _context.TeamScoutingNotes
                .Where(item => item.UserId == CurrentUserId);
        }

        /// <summary>Load teams for the dropdown and select the requested team.</summary>
        /// <param name="selectedTeamId">The team to preselect in the dropdown.</param>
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
        /// <summary>The ID of the signed-in account.</summary>
        private string CurrentUserId =>
            User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException(
                "The signed-in account has no user identifier.");
    }
}