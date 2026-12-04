(() => {
  const out = {nums: [], ranges: [], texts: []};
  document.querySelectorAll('input[type=range]').forEach(e => {
    const b = e.getBoundingClientRect();
    out.ranges.push({val: e.value, x: Math.round(b.x), y: Math.round(b.y), w: Math.round(b.width)});
  });
  document.querySelectorAll('*').forEach(e => {
    if (e.children.length === 0) {
      const t = e.textContent.trim();
      if (t === '500' || t === '10000' || /^\d{3,5}$/.test(t)) {
        const b = e.getBoundingClientRect();
        if (b.width > 0 && b.y > 200 && b.y < 300) {
          out.nums.push({t, x: Math.round(b.x), y: Math.round(b.y), tag: e.tagName});
        }
      }
    }
  });
  const rects = [];
  document.querySelectorAll('div[role=slider], [class*=slider]').forEach(e => {
    const b = e.getBoundingClientRect();
    if (b.width > 100) rects.push({cls: (e.className || '').toString().slice(0, 60), x: Math.round(b.x), y: Math.round(b.y), w: Math.round(b.width)});
  });
  out.sliders = rects.slice(0, 6);
  return JSON.stringify(out);
})()
