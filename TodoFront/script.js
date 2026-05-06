const API = 'http://localhost:5000/api/tasks';
let currentFilter = 'all';

// Сайдбар
function toggleSidebar() {
    const sb = document.getElementById('sidebar');
    const ov = document.getElementById('overlay');
    const isActive = sb.classList.toggle('active');
    ov.style.display = isActive ? 'block' : 'none';
}

// Модальное окно
function openModal() { document.getElementById('taskModal').style.display = 'flex'; }
function closeModal() { 
    document.getElementById('taskModal').style.display = 'none';
    document.getElementById('mTitle').value = '';
    document.getElementById('mDesc').value = '';
    document.getElementById('mDate').value = '';
}

// Загрузка данных
async function loadTasks() {
    try {
        const res = await fetch(API);
        const tasks = await res.json();
        render(tasks);
        updateProgress(tasks);
    } catch (e) {
        console.error("Ошибка загрузки:", e);
    }
}

// Фильтрация
function filterTasks(type) {
    currentFilter = type;
    document.querySelectorAll('.f-btn').forEach(b => b.classList.remove('active'));
    const activeBtn = document.getElementById(`btn-${type}`);
    if(activeBtn) activeBtn.classList.add('active');
    
    document.getElementById('viewTitle').innerText = 
        type === 'all' ? 'Ваши задачи' : type === 'today' ? 'Задачи на сегодня' : 'Выполненные';
    
    loadTasks();
}

// Отрисовка
function render(tasks) {
    const container = document.getElementById('tasksList');
    
    let filtered = tasks;
    if (currentFilter === 'today') {
        const today = new Date().toISOString().split('T')[0];
        filtered = tasks.filter(t => t.deadline && t.deadline.startsWith(today));
    } else if (currentFilter === 'completed') {
        filtered = tasks.filter(t => t.isCompleted);
    }

    if (filtered.length === 0) {
        container.innerHTML = `<p style="text-align:center; color:#aaa; margin-top:20px;">Задач пока нет</p>`;
        return;
    }

    container.innerHTML = filtered.map(t => `
        <div class="task-item">
            <div class="task-info" onclick="toggleComplete(${t.id}, ${t.isCompleted})">
                <h4 style="text-decoration: ${t.isCompleted ? 'line-through' : 'none'}; color: ${t.isCompleted ? '#aaa' : 'inherit'}">
                    ${t.isCompleted ? '✓ ' : ''}${t.title}
                </h4>
                <div class="task-date">
                    <i class="far fa-calendar"></i> ${t.deadline ? t.deadline.split('T')[0] : 'Без срока'}
                </div>
            </div>
            <div class="task-btns">
                <button class="mail-btn" onclick="sendEmail(${t.id})" title="Отправить на почту">
                    <i class="fas fa-envelope"></i>
                </button>
                <button class="del-btn" onclick="deleteTask(${t.id})">
                    <i class="fas fa-trash-alt"></i>
                </button>
            </div>
        </div>
    `).join('');
}

// Создание задачи
async function saveTask() {
    const title = document.getElementById('mTitle').value;
    if (!title) return alert("Введите название!");

    const task = {
        title: title,
        description: document.getElementById('mDesc').value,
        deadline: document.getElementById('mDate').value || null,
        userEmail: document.getElementById('mEmail').value,
        isCompleted: false
    };

    await fetch(API, {
        method: 'POST',
        headers: {'Content-Type': 'application/json'},
        body: JSON.stringify(task)
    });

    closeModal();
    loadTasks();
}

// Удаление
async function deleteTask(id) {
    if(!confirm("Удалить задачу?")) return;
    await fetch(`${API}/${id}`, { method: 'DELETE' });
    loadTasks();
}

// Переключение готовности
async function toggleComplete(id, currentStatus) {
    const res = await fetch(`${API}/${id}`);
    const task = await res.json();
    
    task.isCompleted = !currentStatus;

    await fetch(`${API}/${id}`, {
        method: 'PUT',
        headers: {'Content-Type': 'application/json'},
        body: JSON.stringify(task)
    });
    loadTasks();
}

// Прогресс
function updateProgress(tasks) {
    const total = tasks.length;
    const done = tasks.filter(t => t.isCompleted).length;
    const percent = total === 0 ? 0 : Math.round((done / total) * 100);
    
    const circle = document.getElementById('circleProgress');
    if(circle) circle.style.strokeDasharray = `${percent}, 100`;
    document.getElementById('chartPercent').textContent = `${percent}%`;
}

// Старт
document.addEventListener('DOMContentLoaded', () => {
    loadTasks();
    const grid = document.getElementById('calendarGrid');
    const today = new Date().getDate();
    for(let i=1; i<=30; i++) {
        grid.innerHTML += `<div class="cal-day ${i === today ? 'today' : ''}">${i}</div>`;
    }
});

// SMTP: Отправка
async function sendEmail(id) {
    try {
        const res = await fetch(`${API}/${id}/send`, { method: 'POST' });
        const data = await res.json();
        alert(data.message);
    } catch (e) {
        alert("Ошибка при отправке почты");
    }
}

// IMAP и POP3: Проверка
async function checkMail() {
    try {
        // Запрос количества (IMAP)
        const resCount = await fetch(`${API}/mail/count`);
        const dataCount = await resCount.json();
        document.getElementById('imapCount').innerText = `Писем в ящике: ${dataCount.count} (IMAP)`;

        // Запрос темы (POP3)
        const resSubj = await fetch(`${API}/mail/last-subject`);
        const dataSubj = await resSubj.json();
        document.getElementById('pop3Subject').innerText = `Последняя тема: ${dataSubj.subject} (POP3)`;
    } catch (e) {
        console.error("Ошибка:", e);
        alert("Не удалось проверить почту");
    }
}

/// Настраиваем соединение с бэкендом 
const connection = new signalR.HubConnectionBuilder()
    .withUrl("http://localhost:5000/notifications") 
    .withAutomaticReconnect()
    .build();

// Слушаем событие "TaskUpdated"
connection.on("TaskUpdated", () => {
    console.log("Данные обновлены через сокет!");
    loadTasks(); 
});

// Запускаем сокет
async function startSocket() {
    try {
        await connection.start();
        console.log("SignalR подключен успешно");
    } catch (err) {
        console.error("Ошибка подключения к сокету: ", err);
        setTimeout(startSocket, 5000); 
    }
}

startSocket();