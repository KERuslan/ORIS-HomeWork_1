'use strict';

// Навигация
for (const link of document.querySelectorAll('nav a, .admin-nav > a')) {
    if (link.pathname === location.pathname &&
        (!link.search || link.search === location.search)) {
        link.classList.add('active');
    }
}

// Валидация
const namePattern = /^[\p{L}\p{N}][\p{L}\p{N} _.-]{1,39}$/u;

for (const input of document.querySelectorAll('[data-name]')) {
    input.addEventListener('input', () => {
        const valid = namePattern.test(input.value.trim());
        input.setCustomValidity(
            valid ? '' : 'Имя: 2–40 символов, буквы, цифры, пробел, точка или дефис.'
        );
    });
}

// Админка
for (const form of document.querySelectorAll('form[data-confirm]')) {
    form.addEventListener('submit', event => {
        if (!confirm(form.dataset.confirm)) {
            event.preventDefault();
        }
    });
}

// Редактор
for (const input of document.querySelectorAll('textarea[data-count]')) {
    const counter = document.createElement('span');
    counter.className = 'counter';
    input.parentElement.after(counter);

    function updateCounter() {
        counter.textContent = input.value.length + ' / ' + input.maxLength;
    }

    input.addEventListener('input', updateCounter);
    updateCounter();
}

// AJAX
const refreshButton = document.getElementById('refresh-rooms');

if (refreshButton) {
    refreshButton.addEventListener('click', async () => {
        const list = document.getElementById('room-list');
        const status = document.getElementById('rooms-status');
        const errorMessage = 'Не удалось загрузить комнаты. Попробуйте ещё раз.';

        refreshButton.disabled = true;
        status.textContent = 'Ищем комнаты…';

        try {
            const response = await fetch('/api/rooms');

            if (!response.ok) {
                status.textContent = errorMessage;
                return;
            }

            const rooms = await response.json();
            list.replaceChildren();

            for (const room of rooms) {
                list.append(createRoomCard(room));
            }

            status.textContent = rooms.length
                ? 'Список обновлён.'
                : 'Пока нет комнат. Создайте первую!';
        } catch (error) {
            status.textContent = errorMessage;
        } finally {
            refreshButton.disabled = false;
        }
    });
}

// Собирает одну карточку комнаты из данных сервера
function createRoomCard(room) {
    const card = document.createElement('article');
    card.className = 'room-card';

    const info = document.createElement('div');

    const status = document.createElement('span');
    status.className = 'tag';
    status.textContent = room.Status;

    const title = document.createElement('h3');
    title.textContent = room.Name;

    const host = document.createElement('p');
    host.textContent = room.Host + ' До ' + room.Capacity + ' игроков';

    const description = document.createElement('p');
    description.textContent = room.Description;

    const link = document.createElement('a');
    link.className = 'button outline small';
    link.href = '/game?room=' + room.Id;
    link.textContent = 'Войти в комнату';

    info.append(status, title, host, description);
    card.append(info, link);
    return card;
}

// Ресурсы
for (const button of document.querySelectorAll('.resource-open')) {
    button.addEventListener('click', () => {
        const dialog = document.getElementById(button.dataset.resource);

        if (dialog) {
            dialog.showModal();
        }
    });
}
if (location.pathname === '/resources' && /^#resource-\d+$/.test(location.hash)) {
    const resourceId = location.hash.slice('#resource-'.length);
    const dialog = document.getElementById('resource-dialog-' + resourceId);

    if (dialog) {
        dialog.showModal();
    }
}
