(() => {
  const siteMenuButton = document.querySelector('[data-mobile-menu-toggle]');
  const siteMenu = document.querySelector('[data-mobile-menu]');

  if (siteMenuButton && siteMenu) {
    const closeSiteMenu = () => {
      siteMenu.classList.add('hidden');
      siteMenuButton.setAttribute('aria-expanded', 'false');
      siteMenuButton.setAttribute('aria-label', 'Open navigation menu');
    };
    siteMenuButton.addEventListener('click', () => {
      const open = siteMenuButton.getAttribute('aria-expanded') === 'true';
      siteMenu.classList.toggle('hidden', open);
      siteMenuButton.setAttribute('aria-expanded', String(!open));
      siteMenuButton.setAttribute('aria-label', open ? 'Open navigation menu' : 'Close navigation menu');
    });
    siteMenu.querySelectorAll('a').forEach(link => link.addEventListener('click', closeSiteMenu));
  }

  const sidebar = document.querySelector('[data-admin-sidebar]');
  const overlay = document.querySelector('[data-admin-overlay]');
  const sidebarOpen = document.querySelector('[data-admin-sidebar-open]');
  const sidebarClose = document.querySelector('[data-admin-sidebar-close]');
  const shell = document.querySelector('[data-admin-shell]');
  const main = document.querySelector('[data-admin-main]');
  const collapseButton = document.querySelector('[data-admin-sidebar-collapse]');

  const closeDrawer = () => {
    if (!sidebar || !overlay) return;
    sidebar.classList.add('-translate-x-full');
    sidebar.classList.remove('translate-x-0');
    overlay.classList.add('hidden');
    sidebarOpen?.setAttribute('aria-expanded', 'false');
  };
  const openDrawer = () => {
    if (!sidebar || !overlay) return;
    sidebar.classList.remove('-translate-x-full');
    sidebar.classList.add('translate-x-0');
    overlay.classList.remove('hidden');
    sidebarOpen?.setAttribute('aria-expanded', 'true');
    sidebarClose?.focus();
  };

  sidebarOpen?.addEventListener('click', openDrawer);
  sidebarClose?.addEventListener('click', closeDrawer);
  overlay?.addEventListener('click', closeDrawer);

  const applyCollapsed = collapsed => {
    if (!sidebar || !main) return;
    sidebar.classList.toggle('lg:w-20', collapsed);
    sidebar.classList.toggle('lg:w-72', !collapsed);
    main.classList.toggle('lg:ml-20', collapsed);
    main.classList.toggle('lg:ml-72', !collapsed);
    document.querySelectorAll('[data-sidebar-label]').forEach(label => label.classList.toggle('lg:hidden', collapsed));
    collapseButton?.setAttribute('aria-pressed', String(collapsed));
    collapseButton?.setAttribute('aria-label', collapsed ? 'Expand sidebar' : 'Collapse sidebar');
    collapseButton?.setAttribute('title', collapsed ? 'Expand sidebar' : 'Collapse sidebar');
    shell?.classList.toggle('sidebar-collapsed', collapsed);
  };
  if (collapseButton) {
    let saved = false;
    try { saved = localStorage.getItem('snap-sack-admin-sidebar-collapsed') === 'true'; }
    catch { /* Storage can be disabled; the default layout still works. */ }
    applyCollapsed(saved);
    collapseButton.addEventListener('click', () => {
      const collapsed = collapseButton.getAttribute('aria-pressed') !== 'true';
      applyCollapsed(collapsed);
      try { localStorage.setItem('snap-sack-admin-sidebar-collapsed', String(collapsed)); }
      catch { /* Storage can be disabled; the control still works for this page. */ }
    });
  }

  const profileButton = document.querySelector('[data-admin-profile-toggle]');
  const profileMenu = document.querySelector('[data-admin-profile-menu]');
  const closeProfile = () => {
    profileMenu?.classList.add('hidden');
    profileButton?.setAttribute('aria-expanded', 'false');
  };
  profileButton?.addEventListener('click', () => {
    const open = profileButton.getAttribute('aria-expanded') === 'true';
    profileMenu?.classList.toggle('hidden', open);
    profileButton.setAttribute('aria-expanded', String(!open));
  });
  document.addEventListener('click', event => {
    if (profileMenu && profileButton && !profileMenu.contains(event.target) && !profileButton.contains(event.target)) closeProfile();
  });

  document.querySelectorAll('[data-password-toggle]').forEach(button => {
    button.addEventListener('click', () => {
      const input = document.getElementById(button.dataset.passwordToggle);
      if (!input) return;
      const shouldShow = input.type === 'password';
      input.type = shouldShow ? 'text' : 'password';
      button.textContent = shouldShow ? 'Hide' : 'Show';
      button.setAttribute('aria-label', shouldShow ? 'Hide password' : 'Show password');
      button.setAttribute('aria-pressed', String(shouldShow));
    });
  });

  document.querySelectorAll('[data-review-rating-group]').forEach(group => {
    const radios = [...group.querySelectorAll('input[type="radio"][name="Rating"]')];
    const syncRating = () => {
      const selected = Number(radios.find(radio => radio.checked)?.value || 0);
      group.querySelectorAll('[data-review-star-value]').forEach(star => {
        const filled = Number(star.dataset.reviewStarValue) <= selected;
        star.textContent = filled ? '★' : '☆';
        star.classList.toggle('text-[#f4b321]', filled);
        star.classList.toggle('text-[#c9993f]', !filled);
      });
      const label = group.querySelector('[data-review-rating-label]');
      if (label) label.textContent = selected ? `${selected} ${selected === 1 ? 'star' : 'stars'} selected` : 'Select one to five stars';
      group.setAttribute('aria-label', selected ? `${selected} out of 5 stars selected` : 'Choose a rating from one to five stars');
    };
    radios.forEach(radio => radio.addEventListener('change', syncRating));
    syncRating();
  });

  document.querySelectorAll('[data-image-preview]').forEach(input => {
    input.addEventListener('change', () => {
      const file = input.files?.[0];
      const preview = document.getElementById('admin-image-preview');
      if (!file || !preview) return;
      if (file.size > 5 * 1024 * 1024) {
        input.setCustomValidity('Choose an image smaller than 5 MB.');
        input.reportValidity();
        input.value = '';
        return;
      }
      input.setCustomValidity('');
      preview.src = URL.createObjectURL(file);
    });
  });

  document.querySelectorAll('[data-confirm]').forEach(form => {
    form.addEventListener('submit', event => {
      if (!window.confirm(form.dataset.confirm || 'Are you sure?')) event.preventDefault();
    });
  });

  document.querySelectorAll('[data-admin-toast]').forEach(toast => {
    toast.querySelector('[data-toast-dismiss]')?.addEventListener('click', () => toast.remove());
    window.setTimeout(() => toast.remove(), 6500);
  });

  document.querySelectorAll('[data-submit-form]').forEach(form => {
    form.addEventListener('submit', event => {
      if (event.defaultPrevented || !form.checkValidity()) return;
      const submitButton = form.querySelector('[data-submit-button]');
      if (!submitButton) return;
      submitButton.disabled = true;
      submitButton.querySelector('[data-submit-spinner]')?.classList.remove('hidden');
      submitButton.querySelector('[data-submit-arrow]')?.classList.add('hidden');
      const label = submitButton.querySelector('[data-button-label]');
      if (label) label.textContent = 'Please wait…';
    });
  });

  document.querySelectorAll('[data-address-toggle]').forEach(toggle => {
    const fields = toggle.closest('section')?.querySelector('[data-new-address-fields]');
    if (!fields) return;
    const syncAddressFields = () => {
      fields.classList.toggle('hidden', !toggle.checked);
      fields.querySelectorAll('input, textarea').forEach(input => { input.disabled = !toggle.checked; });
    };
    syncAddressFields();
    toggle.addEventListener('change', syncAddressFields);
  });

  document.addEventListener('keydown', event => {
    if (event.key !== 'Escape') return;
    if (sidebar && !sidebar.classList.contains('-translate-x-full') && window.innerWidth < 1024) {
      closeDrawer();
      sidebarOpen?.focus();
    }
    closeProfile();
    if (siteMenuButton?.getAttribute('aria-expanded') === 'true') {
      siteMenu?.classList.add('hidden');
      siteMenuButton.setAttribute('aria-expanded', 'false');
      siteMenuButton.focus();
    }
  });
})();
