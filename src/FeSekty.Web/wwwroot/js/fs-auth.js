// Sign-up and password-reset screens.
(function () {
    document.querySelectorAll('[data-fs-eye]').forEach(function (btn) {
        btn.addEventListener('click', function () {
            var input = document.getElementById(btn.getAttribute('data-fs-eye'));
            var show = input.type === 'password';
            input.type = show ? 'text' : 'password';
            btn.querySelector('i').className = show ? 'bi bi-eye-slash' : 'bi bi-eye';
            btn.setAttribute('aria-pressed', show ? 'true' : 'false');
        });
    });

    var boxes = Array.prototype.slice.call(document.querySelectorAll('.fs-code-box'));
    function fill(from, text) {
        var digits = text.replace(/\D/g, '').split('');
        for (var i = from; i < boxes.length && digits.length; i++) {
            boxes[i].value = digits.shift();
            boxes[Math.min(i + 1, boxes.length - 1)].focus();
        }
    }
    boxes.forEach(function (box, i) {
        box.addEventListener('input', function () {
            var text = box.value;
            box.value = '';
            fill(i, text);
        });
        box.addEventListener('paste', function (e) {
            e.preventDefault();
            fill(0, e.clipboardData.getData('text'));
        });
        box.addEventListener('keydown', function (e) {
            if (e.key === 'Backspace' && !box.value && i > 0) {
                boxes[i - 1].focus();
            }
        });
    });
    if (boxes.length) {
        boxes[0].focus();
    }

    var resend = document.querySelector('[data-fs-countdown]');
    if (resend) {
        var left = Number(resend.getAttribute('data-fs-countdown'));
        var text = resend.textContent;
        var label = resend.getAttribute('data-fs-label');
        var tick = function () {
            resend.disabled = left > 0;
            resend.textContent = left > 0 ? label + ' 00:' + String(left).padStart(2, '0') : text;
            if (left-- > 0) {
                setTimeout(tick, 1000);
            }
        };
        tick();
    }

    var rules = document.querySelector('[data-fs-rules]');
    if (rules) {
        var source = document.getElementById(rules.getAttribute('data-fs-rules'));
        source.addEventListener('input', function () {
            rules.querySelectorAll('[data-rule]').forEach(function (li) {
                li.classList.toggle('ok', new RegExp(li.getAttribute('data-rule')).test(source.value));
            });
        });
    }
})();
