(function () {
    const form = document.getElementById('afs-checkout-form');
    if (!form) return;
    const button = form.querySelector('.afs-checkout__pay');
    const alertBox = form.querySelector('[data-error]');
    const label = button.textContent;

    function showNetworks() {
        const chosen = form.querySelector('input[name="Option"]:checked');
        form.querySelectorAll('[data-networks-for]').forEach(function (el) {
            const open = !!chosen && el.dataset.networksFor === chosen.value;
            el.hidden = !open;
            el.querySelectorAll('input').forEach(function (i) { i.disabled = !open; });
        });
    }

    function clearErrors() {
        alertBox.hidden = true;
        alertBox.textContent = '';
        form.querySelectorAll('.afs-field__error').forEach(function (el) { el.textContent = ''; });
        form.querySelectorAll('[aria-invalid]').forEach(function (el) { el.removeAttribute('aria-invalid'); });
    }

    function showErrors(errors) {
        let first = null;
        Object.keys(errors).forEach(function (name) {
            const slot = form.querySelector('.afs-field__error[data-for="' + name + '"]');
            if (slot) slot.textContent = errors[name];
            const input = form.querySelector('[name="' + name + '"]');
            if (input) {
                input.setAttribute('aria-invalid', 'true');
                first = first || input;
            }
        });
        if (first) first.focus();
    }

    function fail(message) {
        alertBox.textContent = message;
        alertBox.hidden = false;
        alertBox.scrollIntoView({ block: 'center', behavior: 'smooth' });
    }

    function busy(on) {
        button.disabled = on;
        button.textContent = on ? button.dataset.busy : label;
    }

    function startPayment(pay) {
        const token = form.querySelector('input[name="__RequestVerificationToken"]').value;
        const post = document.createElement('form');
        post.method = 'post';
        post.action = pay.url;
        const fields = { Channel: pay.channel, Operator: pay.operator || '', Phone: pay.phone || '', __RequestVerificationToken: token };
        Object.keys(fields).forEach(function (name) {
            const input = document.createElement('input');
            input.type = 'hidden';
            input.name = name;
            input.value = fields[name];
            post.appendChild(input);
        });
        document.body.appendChild(post);
        post.submit();
    }

    form.addEventListener('change', function (e) {
        if (e.target.name === 'Option') showNetworks();
    });

    form.addEventListener('submit', function (e) {
        e.preventDefault();
        clearErrors();
        busy(true);
        fetch(form.action, {
            method: 'POST',
            body: new FormData(form),
            headers: { 'X-Requested-With': 'XMLHttpRequest' },
            credentials: 'same-origin'
        })
            .then(function (r) { return r.json(); })
            .then(function (data) {
                if (data.pay) return startPayment(data.pay);
                if (data.redirect) return window.location.assign(data.redirect);
                busy(false);
                if (data.errors) return showErrors(data.errors);
                fail(data.error || button.dataset.failed);
            })
            .catch(function () {
                busy(false);
                fail(button.dataset.failed);
            });
    });

    showNetworks();
})();
