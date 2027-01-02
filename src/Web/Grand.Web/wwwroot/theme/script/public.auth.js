(function () {
    document.addEventListener('click', function (e) {
        var button = e.target.closest('[data-afs-reveal]');
        if (!button) return;
        var input = document.getElementById(button.getAttribute('aria-controls'));
        if (!input) return;
        var shown = input.type === 'password';
        input.type = shown ? 'text' : 'password';
        button.textContent = shown ? button.dataset.hide : button.dataset.show;
        button.setAttribute('aria-pressed', shown ? 'true' : 'false');
    });

    document.addEventListener('input', function (e) {
        var input = e.target;
        if (!input.id) return;
        var list = document.querySelector('[data-afs-rules="' + input.id + '"]');
        if (!list) return;
        var met = false;
        try {
            met = new RegExp(list.dataset.pattern).test(input.value);
        } catch (err) {
            return;
        }
        list.querySelectorAll('[data-rule]').forEach(function (rule) {
            rule.classList.toggle('is-met', met);
        });
    });
})();
