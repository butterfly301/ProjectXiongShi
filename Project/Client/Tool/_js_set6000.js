(() => {
  const inp = Array.from(document.querySelectorAll('input[type=text]')).find(e => {
    const b = e.getBoundingClientRect();
    return b.y > 200 && b.y < 300 && b.width > 20 && b.width < 200;
  });
  if (!inp) return 'no input';
  const before = inp.value;
  const setter = Object.getOwnPropertyDescriptor(window.HTMLInputElement.prototype, 'value').set;
  inp.focus();
  setter.call(inp, '6000');
  inp.dispatchEvent(new Event('input', {bubbles: true}));
  inp.dispatchEvent(new Event('change', {bubbles: true}));
  inp.blur();
  return JSON.stringify({before, after: inp.value});
})()
