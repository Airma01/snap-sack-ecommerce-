(() => {
  const root = document.querySelector('[data-admin-dashboard-charts]');
  if (!root) return;

  const parse = (name) => {
    try { return JSON.parse(root.dataset[name] || '[]'); }
    catch { return []; }
  };
  const sales = parse('sales');
  const orders = parse('orders');
  const categories = parse('categories');
  const products = parse('products');
  const colors = ['#6366f1', '#8b5cf6', '#06b6d4', '#10b981', '#f59e0b', '#f43f5e', '#64748b', '#ec4899'];
  const svgNs = 'http://www.w3.org/2000/svg';
  const makeSvg = (tag, attrs = {}) => {
    const element = document.createElementNS(svgNs, tag);
    Object.entries(attrs).forEach(([key, value]) => element.setAttribute(key, String(value)));
    return element;
  };
  const empty = (element, message) => {
    element.replaceChildren();
    const text = document.createElement('p');
    text.className = 'grid min-h-40 place-items-center rounded-xl bg-slate-50 px-5 text-center text-sm font-medium text-slate-500';
    text.textContent = message;
    element.append(text);
  };

  const salesHost = root.querySelector('[data-sales-chart]');
  if (!sales.length || !sales.some(point => Number(point.amount) > 0)) {
    empty(salesHost, 'No paid sales in this period. Verified paid payments will appear here.');
  } else {
    const values = sales.map(point => Number(point.amount) || 0);
    const max = Math.max(...values, 1);
    const width = 780; const height = 280;
    const left = 56; const right = 18; const top = 18; const bottom = 38;
    const plotWidth = width - left - right; const plotHeight = height - top - bottom;
    const x = index => left + (sales.length === 1 ? plotWidth / 2 : index * plotWidth / (sales.length - 1));
    const y = value => top + plotHeight - (value / max) * plotHeight;
    const svg = makeSvg('svg', { viewBox: `0 0 ${width} ${height}`, class: 'block h-64 w-full overflow-visible', role: 'presentation', preserveAspectRatio: 'none' });
    for (let row = 0; row <= 4; row += 1) {
      const gy = top + row * plotHeight / 4;
      svg.append(makeSvg('line', { x1: left, x2: width - right, y1: gy, y2: gy, stroke: '#e2e8f0', 'stroke-dasharray': '4 6' }));
      const label = makeSvg('text', { x: left - 8, y: gy + 4, 'text-anchor': 'end', fill: '#94a3b8', 'font-size': 10 });
      label.textContent = (max * (4 - row) / 4).toLocaleString(undefined, { maximumFractionDigits: 0 });
      svg.append(label);
    }
    const linePoints = values.map((value, index) => `${x(index)},${y(value)}`).join(' ');
    const areaPoints = `${left},${height - bottom} ${linePoints} ${width - right},${height - bottom}`;
    svg.append(makeSvg('polygon', { points: areaPoints, fill: '#6366f1', opacity: '.10' }));
    svg.append(makeSvg('polyline', { points: linePoints, fill: 'none', stroke: '#6366f1', 'stroke-width': 3.5, 'stroke-linecap': 'round', 'stroke-linejoin': 'round' }));
    values.forEach((value, index) => {
      const dot = makeSvg('circle', { cx: x(index), cy: y(value), r: sales.length > 25 ? 2.8 : 4, fill: '#4f46e5', stroke: '#fff', 'stroke-width': 2 });
      const title = makeSvg('title');
      title.textContent = `${new Date(`${sales[index].date}T00:00:00Z`).toLocaleDateString()} · ETB ${value.toLocaleString(undefined, { minimumFractionDigits: 2, maximumFractionDigits: 2 })}`;
      dot.append(title); svg.append(dot);
    });
    [0, Math.floor((sales.length - 1) / 2), sales.length - 1].forEach(index => {
      const label = makeSvg('text', { x: x(index), y: height - 8, 'text-anchor': index === 0 ? 'start' : index === sales.length - 1 ? 'end' : 'middle', fill: '#94a3b8', 'font-size': 10 });
      label.textContent = new Date(`${sales[index].date}T00:00:00Z`).toLocaleDateString(undefined, { month: 'short', day: sales.length > 16 ? undefined : 'numeric', year: sales.length > 40 ? '2-digit' : undefined });
      svg.append(label);
    });
    salesHost.replaceChildren(svg);
  }

  const drawDonut = (host, legend, items, valueOf, formatter, noData) => {
    const total = items.reduce((sum, item) => sum + valueOf(item), 0);
    if (!items.length || total === 0) { empty(host, noData); legend.replaceChildren(); return; }
    const svg = makeSvg('svg', { viewBox: '0 0 160 160', class: 'mx-auto block h-40 w-40 max-w-full', role: 'presentation' });
    const radius = 57; const circumference = 2 * Math.PI * radius;
    svg.append(makeSvg('circle', { cx: 80, cy: 80, r: radius, fill: 'none', stroke: '#f1f5f9', 'stroke-width': 18 }));
    let offset = 0;
    items.forEach((item, index) => {
      const part = valueOf(item); if (part <= 0) return;
      const length = circumference * part / total;
      const circle = makeSvg('circle', { cx: 80, cy: 80, r: radius, fill: 'none', stroke: colors[index % colors.length], 'stroke-width': 18, 'stroke-dasharray': `${length} ${circumference - length}`, 'stroke-dashoffset': -offset, transform: 'rotate(-90 80 80)' });
      const title = makeSvg('title'); title.textContent = `${item.status || item.name}: ${formatter(item)}`; circle.append(title); svg.append(circle);
      offset += length;
    });
    const totalLabel = makeSvg('text', { x: 80, y: 76, 'text-anchor': 'middle', fill: '#0f172a', 'font-size': 24, 'font-weight': 700 });
    totalLabel.textContent = total.toLocaleString(); svg.append(totalLabel);
    const caption = makeSvg('text', { x: 80, y: 96, 'text-anchor': 'middle', fill: '#64748b', 'font-size': 10 });
    caption.textContent = 'total'; svg.append(caption); host.replaceChildren(svg);

    legend.replaceChildren();
    items.forEach((item, index) => {
      const li = document.createElement('li'); li.className = 'flex items-center gap-2 text-slate-600';
      const swatch = document.createElement('span'); swatch.className = 'h-2.5 w-2.5 shrink-0 rounded-full'; swatch.style.backgroundColor = colors[index % colors.length];
      const name = document.createElement('span'); name.className = 'min-w-0 flex-1 truncate'; name.textContent = item.status || item.name;
      const count = document.createElement('span'); count.className = 'font-bold tabular-nums text-slate-800'; count.textContent = formatter(item);
      li.append(swatch, name, count); legend.append(li);
    });
  };

  drawDonut(root.querySelector('[data-order-chart]'), root.querySelector('[data-order-legend]'), orders, item => Number(item.count) || 0, item => (Number(item.count) || 0).toLocaleString(), 'No orders have been placed yet.');
  drawDonut(document.querySelector('[data-category-chart]'), document.querySelector('[data-category-legend]'), categories, item => Number(item.productCount) || 0, item => `${Number(item.productCount) || 0} products · ${Number(item.unitsSold) || 0} sold`, 'No categories or products are available yet.');

  const productHost = document.querySelector('[data-product-chart]');
  const bestSellers = products.filter(item => Number(item.unitsSold) > 0);
  if (!bestSellers.length) empty(productHost, 'Paid product sales will be ranked here when they are available.');
  else {
    const maxSold = Math.max(...bestSellers.map(item => Number(item.unitsSold)));
    productHost.replaceChildren();
    bestSellers.forEach((item, index) => {
      const row = document.createElement('div'); row.className = 'grid grid-cols-[minmax(0,9rem)_minmax(0,1fr)_2.5rem] items-center gap-3';
      const name = document.createElement('span'); name.className = 'truncate text-xs font-semibold text-slate-600'; name.title = item.name; name.textContent = item.name;
      const track = document.createElement('span'); track.className = 'h-2.5 overflow-hidden rounded-full bg-slate-100';
      const bar = document.createElement('span'); bar.className = 'block h-full rounded-full'; bar.style.width = `${Math.max(3, Number(item.unitsSold) / maxSold * 100)}%`; bar.style.backgroundColor = colors[index % colors.length]; track.append(bar);
      const value = document.createElement('span'); value.className = 'text-right text-xs font-bold tabular-nums text-slate-800'; value.textContent = Number(item.unitsSold).toLocaleString();
      row.append(name, track, value); productHost.append(row);
    });
  }
})();
