/* Email Protection Module - Admin Settings JavaScript */

(function() {
    'use strict';

    // Zkratka pro přístup k překladům
    const T = window.EmailProtectionTranslations || {};

    // Escapování hodnot z formuláře / importu před vložením do innerHTML
    function escapeHtml(value) {
        return String(value === undefined || value === null ? '' : value)
            .replace(/&/g, '&amp;')
            .replace(/</g, '&lt;')
            .replace(/>/g, '&gt;')
            .replace(/"/g, '&quot;')
            .replace(/'/g, '&#039;');
    }

    // Pomocná funkce pro českou pluralizaci
    function getPlural(count, singular, few, many)
    {
        if (count === 1) return singular;
        if (count >= 2 && count <= 4) return few;
        return many;
    }

    // Inicializace po načtení DOM
    document.addEventListener('DOMContentLoaded', function() {
        initializeAdminSettings();
    });

    function initializeAdminSettings() {
        initFormValidation();
        initConfigPreview();
        initTooltips();
        initKeyGeneration();
        initTestFunctionality();
        initImportExport();
    }

    // Pokročilá validace formuláře
    function initFormValidation() {
        const form = document.querySelector('form');
        if (!form) return;

        // Validace kódovacího klíče
        const keyInput = document.querySelector('input[name*="EncryptionKey"]');
        if (keyInput) {
            keyInput.addEventListener('input', function() {
                validateEncryptionKey(this);
            });
        }

        // Validace CSS třídy
        const cssClassInput = document.querySelector('input[name*="ProtectedEmailClass"]');
        if (cssClassInput) {
            cssClassInput.addEventListener('input', function() {
                validateCssClass(this);
            });
        }

        // Validace CSS selektorů
        const selectorsInput = document.querySelector('textarea[name*="ExcludedSelectors"]');
        if (selectorsInput) {
            selectorsInput.addEventListener('input', function() {
                validateCssSelectors(this);
            });
        }
    }

    function validateEncryptionKey(input) {
        const value = parseInt(input.value);
        const feedback = getOrCreateFeedback(input);
        
        if (isNaN(value) || value < 1 || value > 255) {
            input.classList.add('is-invalid');
            feedback.textContent = T.encryptionKeyError || 'The encoding key must be a number between 1 and 255';
            feedback.className = 'invalid-feedback';
        } else {
            input.classList.remove('is-invalid');
            input.classList.add('is-valid');
            // Žádné hodnocení "síly" – XOR je jen obfuskace a klíč je součástí výstupu,
            // takže jeho hodnota úroveň ochrany neovlivňuje.
            feedback.textContent = T.validKey || 'Valid key';
            feedback.className = 'valid-feedback';
        }
    }

    function validateCssClass(input) {
        const value = input.value.trim();
        const feedback = getOrCreateFeedback(input);
        const cssClassRegex = /^[a-zA-Z][a-zA-Z0-9_-]*$/;
        
        if (!cssClassRegex.test(value)) {
            input.classList.add('is-invalid');
            feedback.textContent = T.invalidCssClass || 'Invalid CSS class';
            feedback.className = 'invalid-feedback';
        } else {
            input.classList.remove('is-invalid');
            input.classList.add('is-valid');
            feedback.textContent = T.validCssClass || 'Valid CSS class';
            feedback.className = 'valid-feedback';
        }
    }

    function validateCssSelectors(input) {
        const value = input.value.trim();
        if (!value) return;
        
        const feedback = getOrCreateFeedback(input);
        const selectors = value.split(',').map(s => s.trim());
        const invalidSelectors = [];
        
        selectors.forEach(selector => {
            try {
                document.querySelector(selector);
            } catch (e) {
                invalidSelectors.push(selector);
            }
        });
        
        if (invalidSelectors.length > 0) {
            input.classList.add('is-invalid');
            feedback.textContent = `${T.invalidSelectors || 'Invalid selectors:'} ${invalidSelectors.join(', ')}`;
            feedback.className = 'invalid-feedback';
        } else {
            input.classList.remove('is-invalid');
            input.classList.add('is-valid');
            feedback.textContent = `${selectors.length} ${getPlural(
                selectors.length,
                T.validSelectorsSingular || 'valid selector',
                T.validSelectorsFew || 'valid selectors',
                T.validSelectorsMany || 'valid selectors'
            )}`;
            feedback.className = 'valid-feedback';
        }
    }

    function getOrCreateFeedback(input) {
        let feedback = input.parentElement.querySelector('.feedback');
        if (!feedback) {
            feedback = document.createElement('div');
            feedback.className = 'feedback';
            input.parentElement.appendChild(feedback);
        }
        return feedback;
    }

    // Náhled konfigurace v reálném čase
    function initConfigPreview() {
        const previewElement = document.getElementById('config-preview');
        if (!previewElement) return;

        const inputs = document.querySelectorAll('input, select, textarea');
        inputs.forEach(input => {
            input.addEventListener('input', updateConfigPreview);
            input.addEventListener('change', updateConfigPreview);
        });

        updateConfigPreview();
    }

    function updateConfigPreview() {
        const config = gatherConfiguration();
        const previewElement = document.getElementById('config-preview');
        
        if (!previewElement) return;

        const html = `
            <div class="config-preview-content">
                <h6><i class="fa fa-cog"></i> ${T.currentConfiguration || 'Current configuration'}:</h6>
                <div class="row">
                    <div class="col-md-6">
                        <ul class="list-unstyled">
                            <li><strong>${T.status || 'Status'}:</strong> <span class="badge text-bg-${config.enabled ? 'success' : 'warning'}">${config.enabled ? T.active : T.inactive}</span></li>
                            <li><strong>${T.protectionMode || 'Protection mode'}:</strong> ${config.mode === 'RevealOnClick' ? (T.modeReveal || 'Reveal on click') : (T.modeObfuscation || 'Obfuscation')}</li>
                            <li><strong>${T.encryptionKey || 'Encoding Key'}:</strong> ${escapeHtml(config.encryptionKey)}</li>
                            <li><strong>${T.cssClass || 'CSS Class'}:</strong> <code>${escapeHtml(config.cssClass)}</code></li>
                            <li><strong>${T.autoDetection || 'Auto Detection'}:</strong> ${config.autoDetect ? T.yes : T.no}</li>
                            <li><strong>${T.emailIcon || 'Email Icon'}:</strong> ${config.showIcon ? T.yes : T.no}</li>
                        </ul>
                    </div>
                    <div class="col-md-6">
                        <ul class="list-unstyled">
                            <li><strong>${T.cache || 'Cache'}:</strong> ${config.caching ? T.enabled : T.disabled} ${config.caching ? `(${escapeHtml(config.cacheMinutes)} ${T.minutes})` : ''}</li>
                            <li><strong>${T.debugMode || 'Debug Mode'}:</strong> ${config.debug ? T.on : T.off}</li>
                            <li><strong>${T.logging || 'Logging'}:</strong> ${config.logging ? escapeHtml(config.logLevel) : T.off}</li>
                            <li><strong>${T.whitelistDomains || 'Whitelist Domains'}:</strong> ${config.whitelistCount} ${T.domains}</li>
                            <li><strong>${T.blacklistDomains || 'Blacklist Domains'}:</strong> ${config.blacklistCount} ${T.domains}</li>
                        </ul>
                    </div>
                </div>
                ${generateSampleHtml(config)}
            </div>
        `;
        
        previewElement.innerHTML = html;
    }

    function gatherConfiguration() {
        return {
            enabled: getInputValue('EnableEmailProtection', 'checkbox'),
            mode: getInputValue('ProtectionMode') || 'Obfuscation',
            // Prázdné pole = lokalizovaný výchozí text, který editor zobrazuje jako placeholder
            revealText: getInputValue('RevealText') || getInputPlaceholder('RevealText') || 'Show email',
            protectAttributes: getInputValue('ProtectAttributes', 'checkbox'),
            protectStructuredData: getInputValue('ProtectStructuredData', 'checkbox'),
            encryptionKey: getInputValue('EncryptionKey') || '156',
            cssClass: getInputValue('ProtectedEmailClass') || 'email-protected',
            fallbackText: getInputValue('FallbackText') || getInputPlaceholder('FallbackText') || '[Email protected from spam bots]',
            autoDetect: getInputValue('AutoDetectEmails', 'checkbox'),
            showIcon: getInputValue('ShowEmailIcon', 'checkbox'),
            caching: getInputValue('EnableCaching', 'checkbox'),
            cacheMinutes: getInputValue('CacheExpirationMinutes') || '60',
            debug: getInputValue('EnableDebugMode', 'checkbox'),
            logging: getInputValue('EnableLogging', 'checkbox'),
            logLevel: getInputValue('LogLevel') || 'Information',
            whitelistCount: (getInputValue('WhitelistDomains') || '').split(',').filter(d => d.trim()).length,
            blacklistCount: (getInputValue('BlacklistDomains') || '').split(',').filter(d => d.trim()).length
        };
    }

    /** Vrátí placeholder pole (lokalizovaný výchozí text), nebo prázdný řetězec. */
    function getInputPlaceholder(name) {
        const input = document.querySelector(`[name*="${name}"]`);
        return input ? (input.getAttribute('placeholder') || '') : '';
    }

    function getInputValue(name, type = 'text') {
        const input = document.querySelector(`[name*="${name}"]`);
        if (!input) return '';
        
        if (type === 'checkbox') {
            return input.checked;
        }
        return input.value;
    }

    function generateSampleHtml(config) {
        if (!config.enabled) return '';

        if (config.mode === 'RevealOnClick') {
            return `
            <div class="mt-3">
                <h6><i class="fa fa-code"></i> ${T.sampleHtml || 'Sample HTML'}:</h6>
                <pre class="bg-dark text-light p-2 rounded"><code>&lt;span class="${escapeHtml(sampleClasses(config.cssClass))}" role="button" tabindex="0"
      data-email-token="CfDJ8…" data-reveal-url="/email-protection/reveal"&gt;
    ${escapeHtml(config.revealText)}
&lt;/span&gt;</code></pre>
            </div>
        `;
        }

        const encodedEmail = xorEncode('test@example.com', parseInt(config.encryptionKey));
        
        return `
            <div class="mt-3">
                <h6><i class="fa fa-code"></i> ${T.sampleHtml || 'Sample HTML'}:</h6>
                <pre class="bg-dark text-light p-2 rounded"><code>&lt;span class="${escapeHtml(sampleClasses(config.cssClass))}" data-encoded="${escapeHtml(encodedEmail)}"&gt;
    ${escapeHtml(config.fallbackText)}
&lt;/span&gt;</code></pre>
            </div>
        `;
    }

    // Třídy tak, jak je vyrenderuje server (email-protected se přidává vždy)
    function sampleClasses(cssClass) {
        return cssClass && cssClass !== 'email-protected' ? 'email-protected ' + cssClass : 'email-protected';
    }

    // XOR kódování pro náhled – shodné se serverem (UTF-8 bajty, klíč 1–255)
    function xorEncode(text, key) {
        if (isNaN(key) || key < 1 || key > 255) key = 156;
        const bytes = new TextEncoder().encode(text);
        let result = key.toString(16).padStart(2, '0');
        for (let i = 0; i < bytes.length; i++) {
            result += (bytes[i] ^ key).toString(16).padStart(2, '0');
        }
        return result;
    }

    // Inicializace tooltipů
    function initTooltips() {
        const tooltipElements = document.querySelectorAll('[data-toggle="tooltip"]');
        tooltipElements.forEach(element => {
            // Přidání Bootstrap tooltip funkcionality
            element.addEventListener('mouseenter', showTooltip);
            element.addEventListener('mouseleave', hideTooltip);
        });
    }

    function showTooltip(e) {
        const text = e.target.getAttribute('title') || e.target.getAttribute('data-original-title');
        if (!text) return;
        
        const tooltip = document.createElement('div');
        tooltip.className = 'custom-tooltip';
        tooltip.textContent = text;
        document.body.appendChild(tooltip);
        
        const rect = e.target.getBoundingClientRect();
        tooltip.style.position = 'absolute';
        tooltip.style.left = rect.left + (rect.width / 2) - (tooltip.offsetWidth / 2) + 'px';
        tooltip.style.top = rect.top - tooltip.offsetHeight - 5 + 'px';
        tooltip.style.backgroundColor = '#333';
        tooltip.style.color = 'white';
        tooltip.style.padding = '5px 8px';
        tooltip.style.borderRadius = '4px';
        tooltip.style.fontSize = '12px';
        tooltip.style.zIndex = '9999';
        
        e.target._tooltip = tooltip;
    }

    function hideTooltip(e) {
        if (e.target._tooltip) {
            e.target._tooltip.remove();
            e.target._tooltip = null;
        }
    }

    // Generování náhodných klíčů
    function initKeyGeneration() {
        const keyInput = document.querySelector('input[name*="EncryptionKey"]');
        if (!keyInput) return;
        
        const generateButton = document.createElement('button');
        generateButton.type = 'button';
        generateButton.className = 'btn btn-sm btn-outline-secondary ml-2';
        generateButton.innerHTML = `<i class="fa fa-random"></i> ${T.randomKey || 'Random Key'}`;
        generateButton.addEventListener('click', function() {
            keyInput.value = Math.floor(Math.random() * 255) + 1;
            keyInput.dispatchEvent(new Event('input'));
        });
        
        keyInput.parentElement.appendChild(generateButton);
    }

    // Testovací funkcionalita
    function initTestFunctionality() {
        const testSection = document.createElement('div');
        testSection.className = 'card mt-4';
        testSection.innerHTML = `
        <div class="card-header">
            <h5 class="mb-0"><i class="fa fa-vial text-info"></i> ${T.testFunctionality || 'Functionality test'}</h5>
        </div>
        <div class="card-body">
            <div class="row">
                <div class="col-md-5">
                    <label>${T.testEmail || 'Test Email'}:</label>
                    <input type="email" id="test-email" class="form-control" value="test@example.com" placeholder="${T.enterEmail || 'Enter email for test'}">
                    <button type="button" id="test-encode" class="btn btn-primary mt-2">${T.testEncryption || 'Test Encoding'}</button>
                </div>
                <div class="col-md-7">
                    <label>${T.result || 'Result'}:</label>
                    <div id="test-result" class="bg-light p-3 rounded" style="min-height: 100px;">
                        ${T.clickTestToShowResult || 'Click "Test Encoding" to show the result.'}
                    </div>
                </div>
            </div>
        </div>
    `;
        
        const lastCard = document.querySelector('.email-protection-settings .card:last-child');
        if (lastCard) {
            lastCard.parentElement.insertBefore(testSection, lastCard.nextSibling);
        }
        
        document.getElementById('test-encode').addEventListener('click', function() {
            const email = document.getElementById('test-email').value;
            const config = gatherConfiguration();
            
            if (!email) {
                document.getElementById('test-result').innerHTML = `<div class="text-danger">${T.enterEmailAddress || 'Enter email address.'}</div>`;
                return;
            }
            
            const encoded = xorEncode(email, parseInt(config.encryptionKey));
            const html = `
                <div class="mb-2"><strong>${T.originalEmail || 'Original Email'}:</strong> ${escapeHtml(email)}</div>
                <div class="mb-2"><strong>${T.encoded || 'Encoded Email'}:</strong> <code>${escapeHtml(encoded)}</code></div>
                <div class="mb-2"><strong>${T.html || 'HTML'}:</strong></div>
                <pre class="bg-dark text-light p-2 rounded small">&lt;span class="${escapeHtml(sampleClasses(config.cssClass))}" data-encoded="${escapeHtml(encoded)}"&gt;${escapeHtml(config.fallbackText)}&lt;/span&gt;</pre>
            `;
            
            document.getElementById('test-result').innerHTML = html;
        });
    }

    // Import/Export konfigurace
    function initImportExport() {
        const importExportSection = document.createElement('div');
        importExportSection.className = 'card mt-4';
        importExportSection.innerHTML = `
        <div class="card-header">
            <h5 class="mb-0"><i class="fa fa-exchange-alt text-secondary"></i> ${T.importExportConfig || 'Import/Export configuration'}</h5>
        </div>
        <div class="card-body">
            <div class="row">
                <div class="col-md-6">
                    <button type="button" id="export-config" class="btn btn-success btn-block">
                        <i class="fa fa-download"></i> ${T.exportConfiguration || 'Export configuration'}
                    </button>
                </div>
                <div class="col-md-6">
                    <input type="file" id="import-file" accept=".json" style="display: none;">
                    <button type="button" id="import-config" class="btn btn-info btn-block">
                        <i class="fa fa-upload"></i> ${T.importConfiguration || 'Import configuration'}
                    </button>
                </div>
            </div>
        </div>
    `;
        
        const lastCard = document.querySelector('.email-protection-settings .card:last-child');
        if (lastCard) {
            lastCard.parentElement.insertBefore(importExportSection, lastCard.nextSibling);
        }
        
        document.getElementById('export-config').addEventListener('click', exportConfiguration);
        document.getElementById('import-config').addEventListener('click', function() {
            document.getElementById('import-file').click();
        });
        document.getElementById('import-file').addEventListener('change', importConfiguration);
    }

    function exportConfiguration() {
        const config = gatherConfiguration();
        const dataStr = JSON.stringify(config, null, 2);
        const dataBlob = new Blob([dataStr], {type: 'application/json'});
        
        const link = document.createElement('a');
        link.href = URL.createObjectURL(dataBlob);
        link.download = `email-protection-config-${new Date().toISOString().split('T')[0]}.json`;
        link.click();
    }

    function importConfiguration(event) {
        const file = event.target.files[0];
        if (!file) return;
        
        const reader = new FileReader();
        reader.onload = function(e) {
            try {
                const config = JSON.parse(e.target.result);
                applyConfiguration(config);
                alert(T.configImportedSuccess || 'Configuration imported successfully!');
            } catch (error) {
                alert(`${T.configImportError || 'Error importing configuration:'} ${error.message}`);
            }
        };
        reader.readAsText(file);
    }

    // Povolené klíče importu: klíč v JSON -> název pole formuláře + validace hodnoty.
    // Neznámé klíče se ignorují, hodnoty se nikdy nevkládají do HTML ani do selektorů.
    const IMPORT_MAP = {
        enabled:       { field: 'EnableEmailProtection', type: 'bool' },
        mode:          { field: 'ProtectionMode', type: 'string', pattern: /^(Obfuscation|RevealOnClick)$/ },
        revealText:    { field: 'RevealText', type: 'string', maxLength: 100 },
        protectAttributes:     { field: 'ProtectAttributes', type: 'bool' },
        protectStructuredData: { field: 'ProtectStructuredData', type: 'bool' },
        encryptionKey: { field: 'EncryptionKey', type: 'int', min: 1, max: 255 },
        cssClass:      { field: 'ProtectedEmailClass', type: 'string', pattern: /^-?[A-Za-z_][A-Za-z0-9_-]{0,99}$/ },
        fallbackText:  { field: 'FallbackText', type: 'string', maxLength: 200 },
        autoDetect:    { field: 'AutoDetectEmails', type: 'bool' },
        showIcon:      { field: 'ShowEmailIcon', type: 'bool' },
        caching:       { field: 'EnableCaching', type: 'bool' },
        cacheMinutes:  { field: 'CacheExpirationMinutes', type: 'int', min: 1, max: 1440 },
        debug:         { field: 'EnableDebugMode', type: 'bool' },
        logging:       { field: 'EnableLogging', type: 'bool' },
        logLevel:      { field: 'LogLevel', type: 'string', maxLength: 20 }
    };

    function findField(fieldName) {
        // Pevné názvy polí z IMPORT_MAP – žádná data z importu se do selektoru nedostanou
        return document.querySelector(`[name="${fieldName}"], [name$=".${fieldName}"]`);
    }

    function isValidImportValue(rule, value) {
        switch (rule.type) {
            case 'bool':
                return typeof value === 'boolean';
            case 'int': {
                const n = typeof value === 'number' ? value : parseInt(value, 10);
                return Number.isInteger(n) && n >= rule.min && n <= rule.max;
            }
            case 'string':
                return typeof value === 'string' &&
                    (!rule.maxLength || value.length <= rule.maxLength) &&
                    (!rule.pattern || rule.pattern.test(value));
            default:
                return false;
        }
    }

    function applyConfiguration(config) {
        if (!config || typeof config !== 'object' || Array.isArray(config)) {
            throw new Error('Invalid configuration format');
        }

        Object.keys(IMPORT_MAP).forEach(key => {
            if (!Object.prototype.hasOwnProperty.call(config, key)) return;

            const rule = IMPORT_MAP[key];
            const value = config[key];
            if (!isValidImportValue(rule, value)) return;

            const input = findField(rule.field);
            if (!input) return;

            if (input.type === 'checkbox') {
                input.checked = value === true;
            } else {
                input.value = String(value);
            }
            input.dispatchEvent(new Event('change'));
        });
    }

})();