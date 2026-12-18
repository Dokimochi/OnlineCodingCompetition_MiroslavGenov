// Докато решението се проверява, страницата пита сървъра за състоянието му
// и се презарежда веднага щом проверката приключи.
(function () {
    const element = document.getElementById('submission-status');
    if (!element || element.dataset.final === 'true') {
        return;
    }

    const url = element.dataset.statusUrl;
    const poll = async () => {
        try {
            const response = await fetch(url, { headers: { 'Accept': 'application/json' } });
            if (response.ok) {
                const data = await response.json();
                if (data.isFinal) {
                    window.location.reload();
                    return;
                }
            }
        } catch (e) {
            // Временна грешка в мрежата: опитваме отново.
        }
        setTimeout(poll, 1500);
    };

    setTimeout(poll, 1500);
})();
