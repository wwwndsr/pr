using System;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TodoApi.Data;
using TodoApi.Models;
using Microsoft.AspNetCore.SignalR;
using TodoApi.Hubs;

namespace TodoApi.Controllers;

[Route("api/[controller]")]
[ApiController]
public class TasksController : ControllerBase
{
    private readonly TodoContext _context;
    private readonly EmailService _emailService;
    private readonly IHubContext<NotificationHub> _hubContext;

    public TasksController(TodoContext context, EmailService emailService, IHubContext<NotificationHub> hubContext)
    {
        _context = context;
        _emailService = emailService;
        _hubContext = hubContext;
    }

    // 1. Получить все задачи
    [HttpGet]
    public async Task<ActionResult<IEnumerable<TaskItem>>> GetTasks()
    {
        return await _context.Tasks.ToListAsync();
    }

    // 2. Получить одну задачу по ID
    [HttpGet("{id}")]
    public async Task<ActionResult<TaskItem>> GetTask(int id)
    {
        var task = await _context.Tasks.FindAsync(id);
        if (task == null) return NotFound();
        return task;
    }

    // 3. Создать задачу + Уведомление через сокет
    [HttpPost]
    public async Task<ActionResult<TaskItem>> PostTask(TaskItem task)
    {
        _context.Tasks.Add(task);
        await _context.SaveChangesAsync();

        // SIGNALR: Отправляем уведомление всем клиентам
        await _hubContext.Clients.All.SendAsync("TaskUpdated");

        return CreatedAtAction(nameof(GetTask), new { id = task.Id }, task);
    }

    // 4. Обновить задачу + Уведомление через сокет
    [HttpPut("{id}")]
    public async Task<IActionResult> PutTask(int id, TaskItem task)
    {
        if (id != task.Id) return BadRequest();
        _context.Entry(task).State = EntityState.Modified;

        try
        {
            await _context.SaveChangesAsync();
            // SIGNALR: Отправляем уведомление всем клиентам
            await _hubContext.Clients.All.SendAsync("TaskUpdated");
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!_context.Tasks.Any(e => e.Id == id)) return NotFound();
            throw;
        }
        return NoContent();
    }

    // 5. Удалить задачу + Уведомление через сокет
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteTask(int id)
    {
        var task = await _context.Tasks.FindAsync(id);
        if (task == null) return NotFound();

        _context.Tasks.Remove(task);
        await _context.SaveChangesAsync();

        // SIGNALR: Отправляем уведомление всем клиентам
        await _hubContext.Clients.All.SendAsync("TaskUpdated");

        return NoContent();
    }

    // --- МЕТОДЫ ДЛЯ РАБОТЫ С ПОЧТОЙ ---

    [HttpPost("{id}/send")]
    public async Task<IActionResult> SendTaskByEmail(int id)
    {
        var task = await _context.Tasks.FindAsync(id);
        if (task == null) return NotFound("Задача не найдена");

        string targetEmail = string.IsNullOrEmpty(task.UserEmail) ? "test@task.com" : task.UserEmail;
        string subject = $"Задача: {task.Title}";
        string body = $"Напоминание о задаче:\n\nОписание: {task.Description}\nДедлайн: {task.Deadline}\nСтатус: {(task.IsCompleted ? "Выполнено" : "В процессе")}";

        try
        {
            await _emailService.SendEmailAsync(targetEmail, subject, body);
            return Ok(new { message = $"Задача успешно отправлена на {targetEmail} (SMTP)" });
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Ошибка SMTP: {ex.Message}");
        }
    }

    [HttpGet("mail/count")]
    public async Task<IActionResult> GetInboxCount()
    {
        try
        {
            int count = await _emailService.GetMessageCountImapAsync();
            return Ok(new { count = count, protocol = "IMAP" });
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Ошибка IMAP: {ex.Message}");
        }
    }

    [HttpGet("mail/last-subject")]
    public async Task<IActionResult> GetLastMailSubject()
    {
        try
        {
            string subject = await _emailService.GetLastMessageSubjectPop3Async();
            return Ok(new { subject = subject, protocol = "POP3" });
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Ошибка POP3: {ex.Message}");
        }
    }
}