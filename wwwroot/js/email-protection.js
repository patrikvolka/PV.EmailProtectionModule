/**
 * Email Protection Module - Global JavaScript
 * - Režim obfuskace: automatické dekódování adres (data-encoded).
 * - Režim "Zobrazit po kliknutí": adresa se vyžádá ze serveru až po akci uživatele (data-email-token).
 * - Obnova atributů, ve kterých server adresu nahradil (data-ep-attrs).
 * Načítá se přes resource manager (resource "EmailProtection").
 */
(function ()
{
    'use strict';

    // Kontrola, zda už není EmailProtection načtený
    if (window.EmailProtection) {
        return;
    }

    var BASE_CLASS = 'email-protected';
    var DECODE_SELECTOR = '.email-protected[data-encoded]';
    var REVEAL_SELECTOR = '.email-protected[data-email-token]';
    var ATTR_LIST = 'data-ep-attrs';
    var ATTR_PREFIX = 'data-ep-';
    var ATTR_SELECTOR = '[' + ATTR_LIST + ']';
    var ATTR_NAME_PATTERN = /^[a-z][a-z0-9_.-]*$/;

    // Atributy, které se na výsledný odkaz nepřenáší
    var SKIP_ATTRIBUTES = {
        'data-encoded': true,
        'data-email-token': true,
        'data-reveal-url': true,
        'data-original-class': true,
        'data-keep-content': true,
        'class': true,
        'href': true,
        'role': true,
        'tabindex': true,
        'aria-busy': true
    };

    /**
     * Dekóduje řetězec zakódovaný serverem (XOR, UTF-8).
     * Formát: 2 hex znaky klíče + 2 hex znaky na každý bajt.
     * @param {string} encodedString - Zakódovaná hodnota v hex formátu
     * @param {boolean} allowLineBreaks - Povolit tabulátor a konce řádků (hodnoty atributů)
     * @returns {string} - Dekódovaná hodnota, nebo '' pro neplatný vstup
     */
    function decodeString(encodedString, allowLineBreaks)
    {
        if (typeof encodedString !== 'string' ||
            encodedString.length < 4 ||
            encodedString.length % 2 !== 0 ||
            !/^[0-9a-f]+$/i.test(encodedString)) {
            return '';
        }

        var key = parseInt(encodedString.substr(0, 2), 16);
        var bytes = new Uint8Array(encodedString.length / 2 - 1);

        for (var i = 2, j = 0; i < encodedString.length; i += 2, j++) {
            bytes[j] = parseInt(encodedString.substr(i, 2), 16) ^ key;
        }

        try {
            var result = new TextDecoder('utf-8', { fatal: true }).decode(bytes);
            var forbidden = allowLineBreaks ? /[\u0000-\u0008\u000b\u000c\u000e-\u001f\u007f]/ : /[\u0000-\u001f\u007f]/;
            return forbidden.test(result) ? '' : result;
        } catch (e) {
            return '';
        }
    }

    function decodeEmail(encodedString)
    {
        return decodeString(encodedString, false);
    }

    function isValidAddress(value)
    {
        return typeof value === 'string' && value.length > 0 && value.length <= 2048 &&
            value.indexOf('@') > 0 && !/[\u0000-\u001f\u007f]/.test(value);
    }

    /**
     * Nahradí chráněný element odkazem mailto: (nebo textem, pokud je uvnitř jiného odkazu).
     * @returns {HTMLElement|null} vytvořený odkaz
     */
    function replaceWithLink(element, decoded)
    {
        if (!element.parentNode) {
            return null;
        }

        // Hodnota může obsahovat ?subject=… – zobrazuje se jen adresa
        var address = decoded.split('?')[0];
        var keepContent = element.hasAttribute('data-keep-content');

        // Uvnitř jiného odkazu nelze vytvořit vnořený <a> – nahradíme jen textem
        if (element.parentElement && element.parentElement.closest('a')) {
            element.parentNode.replaceChild(document.createTextNode(address), element);
            return null;
        }

        var link = document.createElement('a');
        link.href = 'mailto:' + decoded;
        link.title = 'Poslat email na: ' + address;

        if (keepContent) {
            while (element.firstChild) {
                link.appendChild(element.firstChild);
            }
        } else {
            link.textContent = address;
        }

        // Přenos CSS tříd z data-original-class, jinak z elementu (kromě email-protected)
        var classes = element.getAttribute('data-original-class') ||
            Array.prototype.filter.call(element.classList, function (cls) { return cls !== BASE_CLASS; }).join(' ');
        if (classes) {
            link.className = classes;
        }

        // Přenos ostatních atributů (bez event handlerů a interních atributů)
        for (var i = 0; i < element.attributes.length; i++) {
            var attr = element.attributes[i];
            var name = attr.name.toLowerCase();
            if (!SKIP_ATTRIBUTES[name] && name.indexOf('on') !== 0 && name.indexOf(ATTR_PREFIX) !== 0) {
                link.setAttribute(attr.name, attr.value);
            }
        }

        element.parentNode.replaceChild(link, element);
        return link;
    }

    /* ---------- Režim obfuskace ---------- */

    function decodeElements(scope)
    {
        var elements = scope.querySelectorAll(DECODE_SELECTOR);
        var processedCount = 0;

        for (var i = 0; i < elements.length; i++) {
            var decoded = decodeEmail(elements[i].getAttribute('data-encoded'));
            if (decoded) {
                replaceWithLink(elements[i], decoded);
                processedCount++;
            }
        }

        return processedCount;
    }

    /* ---------- Obnova atributů ---------- */

    function restoreAttributes(scope)
    {
        var elements = scope.querySelectorAll(ATTR_SELECTOR);
        if (scope.nodeType === 1 && scope.matches && scope.matches(ATTR_SELECTOR)) {
            elements = [scope].concat(Array.prototype.slice.call(elements));
        }

        for (var i = 0; i < elements.length; i++) {
            var element = elements[i];
            var names = (element.getAttribute(ATTR_LIST) || '').split(/\s+/);

            for (var n = 0; n < names.length; n++) {
                var name = names[n];
                if (!ATTR_NAME_PATTERN.test(name) || name.indexOf('on') === 0 || SKIP_ATTRIBUTES[name]) {
                    continue;
                }

                var value = decodeString(element.getAttribute(ATTR_PREFIX + name), true);
                if (value) {
                    // U formulářových prvků, které uživatel ještě nezměnil, se tím aktualizuje i vlastnost value
                    element.setAttribute(name, value);
                }
                element.removeAttribute(ATTR_PREFIX + name);
            }

            element.removeAttribute(ATTR_LIST);
        }
    }

    /* ---------- Režim "Zobrazit po kliknutí" ---------- */

    function isSameOriginPath(url)
    {
        // Jen relativní cesta na stejném webu (ochrana před podvrženým atributem v obsahu)
        return typeof url === 'string' && url.charAt(0) === '/' && url.charAt(1) !== '/' && url.charAt(1) !== '\\';
    }

    function revealElement(element)
    {
        if (element.getAttribute('aria-busy') === 'true') {
            return;
        }

        var url = element.getAttribute('data-reveal-url');
        var token = element.getAttribute('data-email-token');
        if (!isSameOriginPath(url) || !token || typeof fetch !== 'function') {
            return;
        }

        element.setAttribute('aria-busy', 'true');

        fetch(url, {
            method: 'POST',
            credentials: 'same-origin',
            headers: {
                'Content-Type': 'application/json',
                'X-Email-Protection': '1'
            },
            body: JSON.stringify({ token: token })
        })
            .then(function (response)
            {
                if (!response.ok) {
                    throw new Error(response.status === 429 ? 'rate-limit' : 'failed');
                }
                return response.json();
            })
            .then(function (data)
            {
                if (!data || !isValidAddress(data.email)) {
                    throw new Error('failed');
                }

                var keepContent = element.hasAttribute('data-keep-content');
                var link = replaceWithLink(element, data.email);

                if (link) {
                    link.focus();
                    // U odkazu s vlastním textem ("Napište nám") uživatel chtěl rovnou psát
                    if (keepContent) {
                        window.location.href = link.href;
                    }
                }
            })
            .catch(function (error)
            {
                element.removeAttribute('aria-busy');
                element.title = error && error.message === 'rate-limit'
                    ? 'Příliš mnoho požadavků, zkuste to prosím později.'
                    : 'E-mail se nepodařilo zobrazit, zkuste to prosím znovu.';
            });
    }

    function findRevealTarget(event)
    {
        var target = event.target;
        return target && target.closest ? target.closest(REVEAL_SELECTOR) : null;
    }

    function onRevealClick(event)
    {
        var element = findRevealTarget(event);
        if (!element) {
            return;
        }

        // Zabrání i navigaci případného nadřazeného odkazu
        event.preventDefault();
        revealElement(element);
    }

    function onRevealKeyDown(event)
    {
        if (event.key !== 'Enter' && event.key !== ' ') {
            return;
        }

        var element = findRevealTarget(event);
        if (!element) {
            return;
        }

        event.preventDefault();
        revealElement(element);
    }

    /* ---------- Inicializace ---------- */

    /**
     * Zpracuje všechny chráněné prvky na stránce (nebo v daném kořeni)
     */
    function updateProtectedElements(root)
    {
        var scope = root && root.querySelectorAll ? root : document;
        restoreAttributes(scope);
        return decodeElements(scope);
    }

    function observeDynamicContent()
    {
        if (typeof MutationObserver === 'undefined' || !document.body) {
            return;
        }

        var scheduled = false;
        var selector = DECODE_SELECTOR + ', ' + ATTR_SELECTOR;

        var observer = new MutationObserver(function (mutations)
        {
            for (var m = 0; m < mutations.length; m++) {
                var added = mutations[m].addedNodes;
                for (var n = 0; n < added.length; n++) {
                    var node = added[n];
                    if (node.nodeType === 1 &&
                        ((node.matches && node.matches(selector)) || (node.querySelector && node.querySelector(selector)))) {
                        if (!scheduled) {
                            scheduled = true;
                            setTimeout(function () { scheduled = false; updateProtectedElements(); }, 50);
                        }
                        return;
                    }
                }
            }
        });

        observer.observe(document.body, { childList: true, subtree: true });
    }

    function initialize()
    {
        document.documentElement.classList.add('js-enabled');
        document.documentElement.classList.remove('no-js');

        updateProtectedElements();
        observeDynamicContent();
    }

    // Kliknutí řešíme delegací – funguje i pro obsah přidaný později
    document.addEventListener('click', onRevealClick);
    document.addEventListener('keydown', onRevealKeyDown);

    // Export pro globální použití
    window.EmailProtection = {
        decodeEmail: decodeEmail,
        updateProtectedElements: updateProtectedElements,
        reveal: revealElement,
        initialize: initialize,
        version: '2.1.0'
    };

    // Atributy obnovit co nejdřív (skript je na konci stránky), aby je ostatní skripty viděly v původní podobě
    restoreAttributes(document);

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', initialize);
    } else {
        initialize();
    }
})();
