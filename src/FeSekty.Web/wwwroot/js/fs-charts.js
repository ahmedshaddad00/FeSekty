(function () {
    var NS = 'http://www.w3.org/2000/svg';
    var uid = 0;
    window.fsCharts = window.fsCharts || {};

    function el(name, attrs, text) {
        var node = document.createElementNS(NS, name);
        Object.keys(attrs || {}).forEach(function (k) { node.setAttribute(k, attrs[k]); });
        if (text !== undefined) { node.textContent = text; }
        return node;
    }

    // A round axis maximum divisible into 4 steps of 1, 2, 2.5 or 5 x 10^n.
    function niceScale(v) {
        if (v <= 4) { return { max: 4, step: 1 }; }
        var raw = v / 4;
        var mag = Math.pow(10, Math.floor(Math.log10(raw)));
        var steps = [1, 2, 2.5, 5, 10];
        for (var i = 0; i < steps.length; i++) {
            var step = steps[i] * mag;
            if (step >= raw && (step >= 1 && step % 1 === 0)) { return { max: step * 4, step: step }; }
        }
        return { max: 40 * mag, step: 10 * mag };
    }

    // Draws a line or bar chart into container at its real size, and again when the width changes.
    // data = { labels: [], counts: [] }; plotHeight = height of the drawing area in px.
    fsCharts.draw = function (container, data, type, plotHeight) {
        var box = typeof container === 'string' ? document.querySelector(container) : container;
        if (!box) { return; }
        box.innerHTML = '';
        box.fsDraw = function () { fsCharts.draw(box, data, type, plotHeight); };
        if (!box.fsObserver && window.ResizeObserver) {
            var width = box.clientWidth;
            box.fsObserver = new ResizeObserver(function () {
                if (box.clientWidth && box.clientWidth !== width) {
                    width = box.clientWidth;
                    box.fsDraw();
                }
            });
            box.fsObserver.observe(box);
        }
        var labels = data.labels || [], counts = data.counts || [];
        var W = Math.max(280, box.clientWidth || 682), L = type === 'bar' ? 32 : 48, R = type === 'bar' ? 0 : 8, T = type === 'bar' ? 18 : 14, B = 32;
        var ph = plotHeight || 230, pw = W - L - R, H = ph + T + B;
        var scale = niceScale(Math.max.apply(null, counts.concat([0])));
        var max = scale.max;
        var svg = el('svg', { viewBox: '0 0 ' + W + ' ' + H, 'class': 'fs-chart-svg', role: 'img' });
        var n = Math.max(labels.length, 1);
        var slot = pw / n;
        var labelEvery = Math.ceil(n / Math.min(12, Math.max(3, Math.floor(pw / 48))));
        var id = 'fsGrad' + (++uid);

        for (var g = 0; g <= 4; g++) {
            var gy = T + ph - (ph * g / 4);
            svg.appendChild(el('line', { x1: L, x2: W - R, y1: gy, y2: gy, 'class': 'fs-chart-grid' }));
            svg.appendChild(el('text', { x: L - 14, y: gy + 4, 'text-anchor': 'end', 'class': 'fs-chart-axis' }, String(scale.step * g)));
        }

        function x(i) { return L + slot * i + slot / 2; }
        function y(v) { return T + ph - (v / max) * ph; }

        if (type === 'bar') {
            var bw = Math.max(6, Math.min(57, slot * 0.6));
            counts.forEach(function (c, i) {
                var top = y(c), h = Math.max(0, T + ph - top), r = Math.min(4, h);
                // Rounded top corners only.
                var x0 = x(i) - bw / 2, x1 = x0 + bw, base = T + ph;
                var d = h <= 0 ? '' : 'M' + x0 + ',' + base + ' V' + (top + r) + ' Q' + x0 + ',' + top + ' ' + (x0 + r) + ',' + top +
                    ' H' + (x1 - r) + ' Q' + x1 + ',' + top + ' ' + x1 + ',' + (top + r) + ' V' + base + ' Z';
                if (d) {
                    var bar = el('path', { d: d, 'class': 'fs-chart-bar' });
                    bar.appendChild(el('title', {}, labels[i] + ': ' + c));
                    svg.appendChild(bar);
                }
                svg.appendChild(el('text', { x: x(i), y: top - 6, 'text-anchor': 'middle', 'class': 'fs-chart-value' }, String(c)));
            });
        } else {
            var defs = el('defs');
            var grad = el('linearGradient', { id: id, x1: 0, y1: 0, x2: 0, y2: 1 });
            grad.appendChild(el('stop', { offset: '0%', 'stop-color': '#12453A', 'stop-opacity': 0.24 }));
            grad.appendChild(el('stop', { offset: '100%', 'stop-color': '#12453A', 'stop-opacity': 0 }));
            defs.appendChild(grad);
            svg.appendChild(defs);
            var pts = counts.map(function (c, i) { return x(i) + ',' + y(c); });
            if (pts.length) {
                svg.appendChild(el('polygon', { points: x(0) + ',' + (T + ph) + ' ' + pts.join(' ') + ' ' + x(counts.length - 1) + ',' + (T + ph), fill: 'url(#' + id + ')' }));
                svg.appendChild(el('polyline', { points: pts.join(' '), 'class': 'fs-chart-line' }));
            }
            counts.forEach(function (c, i) {
                var dot = el('circle', { cx: x(i), cy: y(c), r: 4, 'class': 'fs-chart-dot' });
                dot.appendChild(el('title', {}, labels[i] + ': ' + c));
                svg.appendChild(dot);
            });
        }

        labels.forEach(function (lb, i) {
            if (i % labelEvery === 0) {
                svg.appendChild(el('text', { x: x(i), y: T + ph + 28, 'text-anchor': 'middle', 'class': 'fs-chart-axis' }, lb));
            }
        });
        box.appendChild(svg);
    };

    // Growth text and direction for a stat card: { text: '+12% this month', trend: 'up'|'down' }.
    fsCharts.growth = function (current, previous, suffixKey) {
        var pct = previous > 0 ? Math.round(1000 * (current - previous) / previous) / 10 : (current > 0 ? 100 : 0);
        return {
            text: (pct >= 0 ? '+' : '') + pct + '% ' + fs.l(suffixKey || 'ThisMonthLower'),
            trend: pct >= 0 ? 'up' : 'down'
        };
    };
})();
