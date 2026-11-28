(() => {
  'use strict';
  const profile = document.currentScript.dataset.profile === 'true';
  const form = document.querySelector('.login-form');
  const error = document.querySelector('.login-error');
  document.querySelectorAll('a[href="demo.html"]').forEach(link => { link.href = '/'; });

  async function post(path, body) {
    const response = await fetch(path, {
      method: 'POST', credentials: 'same-origin',
      headers: { 'Content-Type': 'application/x-www-form-urlencoded' }, body
    });
    const data = await response.json();
    if (!response.ok) throw new Error(data.Message || 'Не удалось выполнить запрос');
    return data;
  }

  if (profile) {
    document.title = 'Личный кабинет';
    document.querySelector('.login-title').textContent = 'Личный кабинет';
    document.querySelector('.login-card-body').innerHTML = `
      <div class="login-form">
        <div class="login-field"><div class="login-label login-label-accent">student</div></div>
        <div class="login-field"><div class="login-label">Вход выполнен</div></div>
        <form id="logout-form" action="/auth/logout" method="post">
          <div class="login-submit-wrap"><button class="login-submit-button" type="submit">Выйти</button></div>
        </form><div class="login-error" role="alert"></div>
      </div>`;
    const accountLink = document.querySelector('.global_action_link');
    if (accountLink) { accountLink.textContent = 'student'; accountLink.href = '/user/profile'; }
    document.querySelector('#logout-form').addEventListener('submit', async event => {
      event.preventDefault();
      const button = event.currentTarget.querySelector('button');
      button.disabled = true;
      try { await post('/auth/logout', ''); location.assign('/'); }
      catch (failure) { document.querySelector('.login-error').textContent = failure.message; button.disabled = false; }
    });
    return;
  }

  error.setAttribute('role', 'alert');
  form.addEventListener('submit', async event => {
    event.preventDefault();
    const button = form.querySelector('button[type="submit"]');
    error.textContent = '';
    button.disabled = true;
    try {
      await post('/auth/login', new URLSearchParams(new FormData(form)));
      location.assign('/user/profile');
    } catch (failure) { error.textContent = failure.message; }
    finally { button.disabled = false; }
  });
})();
