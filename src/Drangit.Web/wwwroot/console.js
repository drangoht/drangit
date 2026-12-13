// Enrichissement du prompt de l'accueil (ADR 0008).
//
// Le socle est un formulaire GET qui fonctionne sans ce fichier : chaque commande de filtre
// ou de navigation est une vraie requête, et une adresse partageable. Ce script n'ajoute que
// du confort — la sortie qui s'empile sans recharger, l'historique, la complétion — et se
// retire sans rien emporter d'essentiel.
//
// Il ne connaît ni texte ni règle métier. Les blocs de sortie sont rendus par le serveur,
// traduits et déjà chiffrés ; le script les recopie. Ajouter une commande, c'est ajouter un
// bloc dans la page : rien ici n'a besoin de le savoir.
(function () {
    "use strict";

    var form = document.querySelector(".cli__form");
    var outputs = document.querySelector(".cli__outputs");

    if (!form || !outputs) {
        return;
    }

    var input = form.querySelector("input[name='c']");
    var prompt = form.querySelector(".cli__prompt");
    var screen = document.querySelector(".window__screen");
    var initial = document.querySelector(".cli__initial");
    var log = document.createElement("div");
    var tried = Object.create(null);

    // L'historique survit au rechargement : une commande qui filtre ou qui ouvre une fiche
    // est une vraie navigation (ADR 0008), et la page repart de zéro à chaque fois. Sans
    // cela, la flèche du haut ne rappellerait que les commandes sans effet de bord.
    // sessionStorage plutôt que localStorage : un historique de terminal appartient à la
    // session, pas au navigateur, et il n'a rien à faire là dans six mois.
    var HISTORY_KEY = "drangit.console.history";
    var HISTORY_MAX = 50;

    var history = read();
    var historyIndex = history.length;

    function read() {
        try {
            var stored = JSON.parse(window.sessionStorage.getItem(HISTORY_KEY) || "[]");
            return Array.isArray(stored) ? stored : [];
        } catch (error) {
            // Navigation privée, stockage refusé, contenu abîmé : l'historique est un
            // confort, son absence ne doit rien empêcher.
            return [];
        }
    }

    function remember(line) {
        // Comme un shell qui ignore les doublons : rappeler trois fois « ls » n'aide personne.
        if (history[history.length - 1] !== line) {
            history.push(line);
        }

        if (history.length > HISTORY_MAX) {
            history = history.slice(-HISTORY_MAX);
        }

        historyIndex = history.length;

        try {
            window.sessionStorage.setItem(HISTORY_KEY, JSON.stringify(history));
        } catch (error) {
            // Rien à faire : la commande, elle, part quand même.
        }
    }

    log.className = "cli__log";

    // Dans l'écran, à la suite de ce qui y est déjà écrit et juste au-dessus du prompt, qui
    // en est la dernière ligne : chaque sortie repousse l'invite d'autant, comme dans un
    // terminal.
    form.parentNode.insertBefore(log, form);

    // Les raccourcis sont annoncés seulement maintenant : sans ce fichier, ni Tab ni Ctrl+L
    // ne font quoi que ce soit, et les afficher d'emblée promettrait ce qui n'existe pas.
    var hints = document.querySelector(".cli__hints");

    if (hints) {
        hints.hidden = false;
    }

    // Alias qui n'existent que pour le confort de frappe : le serveur, lui, n'en connaît
    // aucun — ce sont des commandes qui ne le concernent pas.
    var ALIASES = {
        "?": "help",
        "cls": "clear",
        "fun": "eggs",
        "secrets": "eggs",
        "easter": "eggs",
        "quit": "exit",
        "logout": "exit",
    };

    /** Commandes traitées ici même, qui n'ont pas de bloc de sortie à afficher. */
    var LOCAL = ["clear", "history"];

    function outputFor(name) {
        return outputs.querySelector("[data-output='" + (window.CSS && CSS.escape ? CSS.escape(name) : name) + "']");
    }

    /**
     * La sortie que désigne une ligne : la ligne entière d'abord — « apt moo » n'est pas
     * « apt » —, son premier mot ensuite, pour que « uname -a » réponde comme « uname ».
     * Le serveur résout dans le même ordre (Home.razor, OutputFor).
     */
    function nameOf(line) {
        var normalized = line.trim().toLowerCase().split(/\s+/).join(" ");

        if (!normalized) {
            return "";
        }

        if (ALIASES[normalized] || outputFor(normalized)) {
            return ALIASES[normalized] || normalized;
        }

        var first = normalized.split(" ")[0];
        return ALIASES[first] || first;
    }

    /**
     * Les messages du shell lui-même, rédigés par le serveur comme le reste : le script ne
     * fait qu'y glisser la valeur du moment.
     */
    function message(name, value) {
        var template = outputs.querySelector("[data-message='" + name + "']");
        return template ? template.textContent.replace("{0}", value) : value;
    }

    function append(node) {
        log.appendChild(node);

        // L'écran suit sa dernière ligne, comme un terminal qui déroule.
        if (screen) {
            screen.scrollTop = screen.scrollHeight;
        } else {
            node.scrollIntoView({ block: "nearest" });
        }
    }

    function echo(line) {
        var element = document.createElement("p");
        element.className = "cli__echo";

        // L'invite est recopiée avec ses balises, pour garder ses deux couleurs : c'est ainsi
        // qu'un terminal la laisse au-dessus de chaque sortie.
        if (prompt) {
            var copy = document.createElement("span");
            copy.className = "cli__prompt";
            prompt.childNodes.forEach(function (node) {
                copy.appendChild(node.cloneNode(true));
            });
            element.appendChild(copy);
            element.appendChild(document.createTextNode(" "));
        }

        element.appendChild(document.createTextNode(line));
        append(element);
    }

    function write(text, className) {
        var element = document.createElement("pre");
        element.className = className || "";
        element.textContent = text;
        append(element);
    }

    /**
     * Neuf lignes de glyphes, pour le seul bloc qui demande un effet. Elles sont écrites,
     * pas animées : quarante images par seconde derrière un texte ne se lisent pas, et
     * l'effet tiendrait de la nuisance plus que du clin d'œil.
     */
    function rain() {
        var glyphes = "アイウエオカキクケコサシスセソタチツテト01001101";
        var lines = [];

        for (var row = 0; row < 9; row++) {
            var line = "";

            for (var column = 0; column < 58; column++) {
                line += Math.random() < 0.22
                    ? " "
                    : glyphes.charAt(Math.floor(Math.random() * glyphes.length));
            }

            lines.push(line);
        }

        write(lines.join("\n"), "cli__rain");
    }

    /** Marque d'un signe les commandes inutiles déjà essayées, et compte ce qui reste. */
    function markEggs(node) {
        var items = node.querySelectorAll("[data-egg]");
        var found = 0;

        for (var index = 0; index < items.length; index++) {
            var item = items[index];

            if (tried[item.getAttribute("data-egg")]) {
                item.classList.add("cli__egg--found");
                found++;
            }
        }

        node.setAttribute("data-found", found + "/" + items.length);
    }

    function show(name, node) {
        var copy = node.cloneNode(true);

        copy.removeAttribute("hidden");
        copy.classList.add("cli__output");

        if (name === "eggs") {
            markEggs(copy);
        }

        if (node.getAttribute("data-effect") === "rain") {
            rain();
        }

        append(copy);
    }

    /**
     * Rend la main au formulaire quand la commande ne se traite pas ici : filtrer, ouvrir une
     * fiche, changer de page sont des navigations, et c'est le serveur qui les décide.
     */
    /**
     * Vide l'écran entier, et pas seulement ce que le prompt y a ajouté : ce que le serveur
     * avait écrit — bannière, liste, compteur — en fait partie. La prochaine commande qui
     * navigue recharge la page et le remet, comme un « ls » après un « clear ».
     */
    function clear() {
        log.replaceChildren();

        if (initial) {
            initial.hidden = true;
        }
    }

    /** Dit si la ligne se traite ici même, sans rien demander au serveur. */
    function isLocal(line) {
        var name = nameOf(line);
        return !!name && (!!outputFor(name) || LOCAL.indexOf(name) >= 0);
    }

    /** Écrit la sortie d'une ligne locale ; l'écho, lui, est déjà fait. */
    function handle(line) {
        var name = nameOf(line);

        if (name === "clear") {
            clear();
            return;
        }

        var node = outputFor(name);
        tried[name] = true;

        if (name === "history") {
            var width = String(history.length).length;

            write(history.map(function (entry, index) {
                return " " + String(index + 1).padStart(Math.max(width, 4)) + "  " + entry;
            }).join("\n"));
            return;
        }

        show(name, node);
    }

    /**
     * L'expansion d'historique de bash : « !! », « !42 », « !-2 », « !ls ». Rend la ligne
     * développée, ou null quand l'évènement n'existe pas.
     */
    function expand(line) {
        if (line.charAt(0) !== "!" || line.length < 2) {
            return line;
        }

        var designator = line.slice(1).split(/\s/)[0];
        var rest = line.slice(1 + designator.length);
        var found;

        if (designator === "!") {
            found = history[history.length - 1];
        } else if (/^-?\d+$/.test(designator)) {
            var number = parseInt(designator, 10);
            found = number > 0 ? history[number - 1] : history[history.length + number];
        } else {
            for (var index = history.length - 1; index >= 0 && found === undefined; index--) {
                if (history[index].indexOf(designator) === 0) {
                    found = history[index];
                }
            }
        }

        return found === undefined ? null : found + rest;
    }

    /** Vocabulaire de la complétion, lu dans la page : rien n'est répété ici. */
    function candidates(word, before) {
        var pool = before ? [] : LOCAL.slice();

        // Les sorties se complètent mot à mot, comme bash complète une commande puis son
        // argument : après « man », « man ls » propose « ls », pas la ligne entière. Elles
        // passent après les noms lus à l'écran, qui gardent leur casse — « README.md » plutôt
        // que le nom de sortie, en minuscules, de « cat readme.md ».
        var lead = before ? before.toLowerCase().split(/\s+/) : [];
        var outputWords = [];

        outputs.querySelectorAll("[data-output]").forEach(function (node) {
            var words = node.getAttribute("data-output").split(" ");
            var follows = words.length > lead.length && lead.every(function (leading, index) {
                return words[index] === leading;
            });

            if (follows) {
                outputWords.push(words[lead.length]);
            }
        });

        // Les sujets et les langages se lisent dans les sorties de « topics » et de « langs » :
        // ce sont les seuls endroits de la page qui les énumèrent (ADR 0010).
        function facets(output, flag) {
            pool = [];
            outputs.querySelectorAll("[data-output='" + output + "'] li").forEach(function (item) {
                pool.push(flag + item.firstChild.textContent.trim());
            });
        }

        if (word.indexOf("--topic=") === 0) {
            facets("topics", "--topic=");
        } else if (word.indexOf("--lang=") === 0) {
            facets("langs", "--lang=");
        } else if (word.charAt(0) === "-") {
            pool = ["--topic=", "--lang=", "--demo", "--no-archived", "--help"];
        } else {
            document.querySelectorAll(".listing__name").forEach(function (cell) {
                pool.push(cell.textContent.replace(/^\s*\S+\//, "").trim());
            });

            pool = pool.concat(outputWords);
        }

        // Dédupliqué, sans tenir compte de la casse : l'écran empile les sorties (ADR 0011),
        // donc un même dépôt y figure autant de fois qu'il a été listé, et un fichier y côtoie
        // son nom de sortie. Sans cela, « cd dran » proposerait deux fois les mêmes noms.
        var prefix = word.toLowerCase();
        var seen = Object.create(null);

        return pool.filter(function (candidate) {
            var key = candidate.toLowerCase();

            if (key.indexOf(prefix) !== 0 || seen[key]) {
                return false;
            }

            seen[key] = true;
            return true;
        });
    }

    /** Le plus long début commun à toutes les propositions, sans tenir compte de la casse. */
    function commonPrefix(words) {
        var prefix = words[0];

        words.forEach(function (word) {
            while (word.toLowerCase().indexOf(prefix.toLowerCase()) !== 0) {
                prefix = prefix.slice(0, -1);
            }
        });

        return prefix;
    }

    /** Les propositions en colonnes, lues de haut en bas, comme bash les écrit sur 80 colonnes. */
    function columns(words) {
        var width = Math.max.apply(null, words.map(function (word) { return word.length; })) + 2;
        var perLine = Math.max(1, Math.floor(80 / width));
        var rows = Math.ceil(words.length / perLine);
        var lines = [];

        for (var row = 0; row < rows; row++) {
            var line = "";

            for (var column = 0; column < perLine; column++) {
                var word = words[column * rows + row];

                if (word !== undefined) {
                    line += word.padEnd(width);
                }
            }

            lines.push(line.trimEnd());
        }

        return lines.join("\n");
    }

    var tabPressedLast = false;

    /**
     * La complétion de bash : un seul candidat se complète d'un coup, suivi d'une espace ;
     * plusieurs se complètent jusqu'à leur début commun ; un second Tab les liste.
     */
    function complete() {
        var parts = input.value.split(/\s+/);
        var word = parts[parts.length - 1];
        var again = tabPressedLast;

        tabPressedLast = true;

        if (!word) {
            return;
        }

        var matches = candidates(word, parts.slice(0, -1).join(" ").trim());

        if (matches.length === 0) {
            return;
        }

        if (matches.length === 1) {
            parts[parts.length - 1] = matches[0];
            input.value = parts.join(" ") + (/=$/.test(matches[0]) ? "" : " ");
            return;
        }

        var prefix = commonPrefix(matches);

        if (prefix.length > word.length) {
            parts[parts.length - 1] = prefix;
            input.value = parts.join(" ");
        } else if (again) {
            echo(input.value);
            write(columns(matches), "cli__hint");
        }
    }

    /** Le dossier courant d'une page, tel que son invite l'écrit. */
    function cwdOf(page) {
        var cwd = page.querySelector(".cli__form .cli__cwd");
        return cwd ? cwd.textContent : "";
    }

    /**
     * Fait sienne la page d'un autre dossier : son invite, son titre, le champ caché qui
     * renvoie le dossier au serveur, et ses sorties — celles d'un dossier de dépôt dépendent
     * du dépôt (« cat README.md », « tree »), le script doit donc reprendre celles de la page
     * qu'il est allé chercher.
     */
    function moveTo(page, fetchedOutputs) {
        var fetchedPrompt = page.querySelector(".cli__form .cli__prompt");
        var fetchedTitle = page.querySelector(".window__name");
        var title = document.querySelector(".window__name");
        var fetchedCwd = page.querySelector(".cli__form input[name='cwd']");
        var cwd = form.querySelector("input[name='cwd']");

        if (fetchedPrompt) {
            prompt.replaceChildren.apply(prompt, Array.prototype.slice.call(fetchedPrompt.childNodes));
        }

        if (fetchedTitle && title) {
            title.textContent = fetchedTitle.textContent;
        }

        if (cwd) {
            cwd.remove();
        }

        if (fetchedCwd) {
            form.appendChild(fetchedCwd);
        }

        if (fetchedOutputs) {
            outputs.replaceChildren.apply(outputs, Array.prototype.slice.call(fetchedOutputs.childNodes));
        }
    }

    /**
     * Demande la commande au serveur et empile ce qu'il répond, sans quitter la page.
     *
     * Le script ne gagne aucune règle au passage : il ne sait toujours pas ce qu'est un
     * sujet ni comment filtrer. Il envoie la ligne à l'adresse qu'aurait suivie le
     * formulaire, et recopie le bloc que le serveur a rendu — même travail que pour les
     * sorties déjà présentes dans la page, à ceci près qu'il faut aller le chercher.
     *
     * Deux cas où l'on rend la main au navigateur : la réponse ne contient pas d'écran —
     * « open » et « cd » mènent ailleurs, et on veut vraiment y aller — ou la requête a
     * échoué, auquel cas la navigation ordinaire reste le filet.
     */
    function fetchInto(line, action) {
        // Les mêmes champs que le formulaire aurait envoyés : la ligne, et le dossier courant
        // quand on est dans celui d'un dépôt.
        var parameters = new URLSearchParams();
        var cwd = form.querySelector("input[name='cwd']");

        if (cwd) {
            parameters.set("cwd", cwd.value);
        }

        parameters.set("c", line);

        var url = action + (action.indexOf("?") < 0 ? "?" : "&") + parameters.toString();

        window.fetch(url, { headers: { "Accept": "text/html" } })
            .then(function (response) {
                return response.text().then(function (html) {
                    return { html: html, url: response.url, redirected: response.redirected };
                });
            })
            .then(function (result) {
                var page = new DOMParser().parseFromString(result.html, "text/html");
                var screenful = page.querySelector(".cli__screenful");

                if (!screenful) {
                    window.location.href = result.url;
                    return;
                }

                // La ligne de commande du fragment ferait doublon : l'écho, juste au-dessus,
                // montre déjà ce qui a été tapé. Sauf quand le dossier a changé : après un
                // « cd », elle montre la nouvelle invite et le « ls -la » qui suit (ADR-0012).
                var echoed = screenful.querySelector(".cli__line");
                var moved = cwdOf(page) !== cwdOf(document);

                if (echoed && !moved) {
                    echoed.remove();
                }

                // Les sorties du fragment sont masquées et feraient double emploi avec celles
                // de la page, qui reprennent leur place ci-dessous.
                var fetchedOutputs = screenful.querySelector(".cli__outputs");

                if (fetchedOutputs) {
                    fetchedOutputs.remove();
                }

                if (moved) {
                    moveTo(page, fetchedOutputs);
                }

                screenful.classList.add("cli__output");
                append(screenful);

                // L'adresse suit ce qui est affiché : la page reste rechargeable et
                // partageable, et le bouton « précédent » retrouve l'état d'avant. Seulement
                // quand le serveur a donné une adresse : une réponse rendue sur place
                // (« command not found », ADR-0013) n'en a pas, et « ?c=… » ne doit pas
                // rester dans la barre.
                if (result.redirected) {
                    window.history.pushState({}, "", result.url);
                }
            })
            .catch(function () {
                window.location.href = url;
            });
    }

    form.addEventListener("submit", function (event) {
        var typed = input.value.trim();
        var line = expand(typed);

        stopSearch();

        if (!typed) {
            // Entrée sur une ligne vide : une nouvelle invite, rien d'autre.
            event.preventDefault();
            echo("");
            return;
        }

        if (line === null) {
            event.preventDefault();
            echo(typed);
            write(message("event-not-found", typed.split(/\s/)[0]));
            input.value = "";
            return;
        }

        if (line !== typed) {
            // Bash montre ce qu'il a développé avant de l'exécuter, et l'enregistre développé.
            event.preventDefault();
            echo(typed);
            write(line);
            input.value = line;
        } else if (line) {
            echo(line);
        }

        if (line) {
            // Avant le départ du formulaire : quand la commande navigue, ce code ne sera
            // plus là pour le faire.
            remember(line);
        }

        if (isLocal(line)) {
            event.preventDefault();
            handle(line);
            input.value = "";
            return;
        }

        // Tout le reste est une navigation que le serveur décide. On la fait faire en
        // arrière-plan pour que la sortie s'empile, comme dans un terminal, au lieu de
        // recharger la page et d'effacer ce qui précède.
        if (line && window.fetch && window.DOMParser) {
            event.preventDefault();
            fetchInto(line, form.getAttribute("action") || ".");
            input.value = "";
        } else if (line !== typed) {
            // Sans fetch, la ligne développée part par le formulaire, comme une saisie.
            form.submit();
        }
    });

    // Cliquer dans l'écran rend la main au prompt, comme dans un terminal — sauf si l'on
    // vient de sélectionner du texte, auquel cas on voulait le copier, pas taper.
    if (screen) {
        screen.addEventListener("mouseup", function () {
            if (!String(window.getSelection())) {
                input.focus();
            }
        });
    }

    // Le bouton « précédent » doit défaire ce que pushState a écrit. Le DOM, lui, ne revient
    // pas en arrière tout seul : on recharge l'adresse retrouvée, qui rend exactement ce que
    // le serveur rendrait.
    window.addEventListener("popstate", function () {
        window.location.reload();
    });

    // Le curseur en bloc de GNOME Terminal, à la place du trait du navigateur. Le champ reste
    // un vrai champ — sélection, copier-coller, saisie mobile — ; le bloc n'en est que
    // l'image, posée à la colonne du caret. Sans ce script, le trait reste, et rien ne manque.
    var field = document.createElement("span");
    var cursor = document.createElement("span");

    field.className = "cli__field";
    cursor.className = "cli__cursor";
    cursor.setAttribute("aria-hidden", "true");
    input.parentNode.insertBefore(field, input);
    field.appendChild(input);
    field.appendChild(cursor);
    form.classList.add("cli__form--cursor");

    function placeCursor() {
        var column = input.selectionStart === null ? input.value.length : input.selectionStart;

        cursor.style.left = "calc(" + column + "ch - " + input.scrollLeft + "px)";

        // Un terminal cesse de clignoter pendant qu'on tape : on relance le cycle à chaque
        // mouvement pour que le bloc reste plein tant que les touches s'enchaînent.
        cursor.style.animation = "none";
        void cursor.offsetWidth;
        cursor.style.animation = "";
    }

    ["input", "keyup", "click", "focus", "select"].forEach(function (type) {
        input.addEventListener(type, placeCursor);
    });

    document.addEventListener("selectionchange", function () {
        if (document.activeElement === input) {
            placeCursor();
        }
    });

    // Le curseur est dans la ligne de commande dès l'arrivée : on ouvre un terminal pour y
    // taper. `preventScroll` évite que la page saute jusqu'au champ, qui est en bas du cadre.
    input.focus({ preventScroll: true });
    placeCursor();

    /**
     * La recherche arrière de readline (Ctrl+R). Tant qu'elle dure, l'invite devient
     * « (reverse-i-search)`…': » et la ligne montre la commande trouvée ; les touches tapées
     * allongent la recherche au lieu d'écrire.
     */
    var search = null;

    function showSearch() {
        var failed = search.query && search.match === -1;

        prompt.textContent = message(failed ? "reverse-search-failed" : "reverse-search", search.query);

        if (search.match >= 0) {
            input.value = history[search.match];
            var at = input.value.indexOf(search.query);
            input.setSelectionRange(at, at);
        }

        placeCursor();
    }

    function findBackward(from) {
        for (var index = from; index >= 0; index--) {
            if (history[index].indexOf(search.query) >= 0) {
                return index;
            }
        }

        return -1;
    }

    function startSearch() {
        search = { query: "", match: -1, original: input.value, prompt: Array.prototype.slice.call(prompt.childNodes) };
        showSearch();
    }

    function stopSearch() {
        if (!search) {
            return;
        }

        prompt.replaceChildren.apply(prompt, search.prompt);
        search = null;
        input.setSelectionRange(input.value.length, input.value.length);
        placeCursor();
    }

    function searchKey(event) {
        if (event.key === "r" && event.ctrlKey) {
            var older = findBackward((search.match >= 0 ? search.match : history.length) - 1);

            if (older >= 0) {
                search.match = older;
            }
        } else if ((event.key === "g" || event.key === "c") && event.ctrlKey) {
            input.value = search.original;
            stopSearch();
            return;
        } else if (event.key === "Backspace" || (event.key.length === 1 && !event.ctrlKey && !event.metaKey && !event.altKey)) {
            // La saisie passe par beforeinput, qui voit aussi les claviers virtuels et les
            // méthodes de saisie, là où keydown ne voit qu'un clavier physique.
            return;
        } else {
            // Échap, les flèches, Début, Fin : la commande trouvée reste sur la ligne, à éditer.
            stopSearch();
            return;
        }

        event.preventDefault();
        showSearch();
    }

    input.addEventListener("beforeinput", function (event) {
        // Entrée passe aussi par ici : l'annuler annulerait l'envoi du formulaire, qui
        // exécute la commande trouvée.
        if (!search || event.inputType === "insertLineBreak") {
            return;
        }

        event.preventDefault();

        if (event.inputType === "deleteContentBackward") {
            search.query = search.query.slice(0, -1);
            search.match = search.query ? findBackward(history.length - 1) : -1;
        } else if (event.data) {
            search.query += event.data;
            search.match = findBackward(search.match >= 0 ? search.match : history.length - 1);
        }

        showSearch();
    });

    /** Coupe la ligne autour du curseur, comme les raccourcis d'effacement de readline. */
    function cut(keepBefore) {
        var at = input.selectionStart;

        input.value = keepBefore ? input.value.slice(0, at) : input.value.slice(at);
        at = keepBefore ? at : 0;
        input.setSelectionRange(at, at);
    }

    // Le prompt défile avec l'écran : remonté pour relire une sortie, il sort du cadre. Une
    // touche ramène l'écran à sa dernière ligne, comme le « défiler à la frappe » de GNOME
    // Terminal. Une touche de modification seule n'écrit rien : elle ne déplace rien non plus.
    input.addEventListener("keydown", function (event) {
        if (screen && ["Shift", "Control", "Alt", "Meta"].indexOf(event.key) < 0) {
            screen.scrollTop = screen.scrollHeight;
        }
    });

    input.addEventListener("keydown", function (event) {
        if (event.key === "Enter") {
            return;
        }

        if (search) {
            searchKey(event);
            return;
        }

        if (event.key !== "Tab") {
            tabPressedLast = false;
        }

        var ctrl = event.ctrlKey && !event.altKey && !event.metaKey;
        var length = input.value.length;

        if (event.key === "ArrowUp" && historyIndex > 0) {
            event.preventDefault();
            historyIndex--;
            input.value = history[historyIndex];
        } else if (event.key === "ArrowDown") {
            event.preventDefault();
            historyIndex = Math.min(historyIndex + 1, history.length);
            input.value = historyIndex < history.length ? history[historyIndex] : "";
        } else if (event.key === "Tab") {
            event.preventDefault();
            complete();
        } else if (ctrl && event.key === "l") {
            event.preventDefault();
            clear();
        } else if (ctrl && event.key === "c") {
            // Avec une sélection, Ctrl+C reste la copie du navigateur : on ne vole pas le
            // presse-papiers à qui voulait copier une commande.
            if (input.selectionStart !== input.selectionEnd) {
                return;
            }

            event.preventDefault();
            echo(input.value + "^C");
            input.value = "";
            historyIndex = history.length;
        } else if (ctrl && event.key === "d" && !input.value) {
            // Ctrl+D sur une ligne vide ferme la session, comme « exit ».
            event.preventDefault();
            input.value = "exit";
            form.requestSubmit ? form.requestSubmit() : form.submit();
        } else if (ctrl && event.key === "r") {
            event.preventDefault();
            startSearch();
        } else if (ctrl && event.key === "a") {
            event.preventDefault();
            input.setSelectionRange(0, 0);
        } else if (ctrl && event.key === "e") {
            event.preventDefault();
            input.setSelectionRange(length, length);
        } else if (ctrl && event.key === "u") {
            event.preventDefault();
            cut(false);
        } else if (ctrl && event.key === "k") {
            event.preventDefault();
            cut(true);
        }
    });
}());
