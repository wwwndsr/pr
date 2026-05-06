using Microsoft.EntityFrameworkCore;
using TodoApi.Data;
using TodoApi.Models;
using TodoApi.Hubs; // Не забудь добавить namespace твоего хаба

var builder = WebApplication.CreateBuilder(args);

// 1. Регистрируем контроллеры
builder.Services.AddControllers();

// 2. Подключаем PostgreSQL
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<TodoContext>(options =>
    options.UseNpgsql(connectionString));

// 3. Настраиваем CORS (Исправлено для SignalR)
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowUI", policy =>
    {
        policy.WithOrigins("http://localhost", "http://127.0.0.1") 
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials(); 
    });
});

builder.Services.AddScoped<EmailService>();
builder.Services.AddSignalR(); // Регистрация SignalR

var app = builder.Build();

// 4. Автоматическое создание таблиц
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<TodoContext>();
        context.Database.EnsureCreated();
        Console.WriteLine("--- БАЗА ДАННЫХ ГОТОВА К РАБОТЕ ---");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"--- ОШИБКА ПРИ СОЗДАНИИ БАЗЫ: {ex.Message} ---");
    }
}

// 5. Middleware 
app.UseCors("AllowUI"); 

app.MapControllers();
app.MapHub<NotificationHub>("/notifications"); 

app.Run();