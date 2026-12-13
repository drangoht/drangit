// Les calculs du prompt de l'accueil, sans DOM ni réseau (ADR-0014).
//
// console.js câble les touches, le formulaire et l'écran ; ce fichier ne fait que calculer :
// développer « !! », trouver le début commun de propositions, les ranger en colonnes, dire
// quelle sortie désigne une ligne. Il ne connaît pas plus de règle métier que console.js
// (ADR 0008) — ce sont des calculs de présentation, sortis pour être testés par Node
// (tests/console).
(function (root) {
    "use strict";

    /**
     * Développe un désignateur d'historique comme bash : « !! », « !N », « !-N », « !préfixe ».
     * Rend la ligne telle quelle quand elle n'en commence pas par un, et null quand le
     * désignateur ne désigne rien — bash répond alors « event not found ».
     */
    function expand(line, history) {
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

    /**
     * La sortie que désigne une ligne : la ligne entière d'abord — « apt moo » n'est pas
     * « apt » —, son premier mot ensuite, pour que « uname -a » réponde comme « uname ».
     * Le serveur résout dans le même ordre (Home.razor, OutputFor).
     */
    function nameOf(line, hasOutput, aliases) {
        var normalized = line.trim().toLowerCase().split(/\s+/).join(" ");

        if (!normalized) {
            return "";
        }

        if (aliases[normalized] || hasOutput(normalized)) {
            return aliases[normalized] || normalized;
        }

        var first = normalized.split(" ")[0];
        return aliases[first] || first;
    }

    /**
     * Les sorties se complètent mot à mot, comme bash complète une commande puis son
     * argument : après « man », « man ls » propose « ls », pas la ligne entière.
     */
    function nextWords(names, before) {
        var lead = before ? before.toLowerCase().split(/\s+/) : [];
        var words = [];

        names.forEach(function (name) {
            var parts = name.split(" ");
            var follows = parts.length > lead.length && lead.every(function (leading, index) {
                return parts[index] === leading;
            });

            if (follows) {
                words.push(parts[lead.length]);
            }
        });

        return words;
    }

    /**
     * Les propositions qui commencent par le mot, une fois chacune sans tenir compte de la
     * casse : la première venue l'emporte. L'écran empile les sorties (ADR 0011), donc un même
     * dépôt y figure autant de fois qu'il a été listé, et un fichier y côtoie son nom de
     * sortie, en minuscules.
     */
    function matching(pool, word) {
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

    /**
     * La ligne sans son pagineur : « cmd | less » se lit comme « cmd », « less FICHIER »
     * comme « cat FICHIER ». Le serveur la réduit de même (Terminal.UnpagedOf) ; seul le
     * script pagine, la page sans lui défile et c'est tout.
     */
    function pagerOf(line) {
        var piped = /^(.*?)\s*\|\s*(less|more)\s*$/i.exec(line);

        if (piped && piped[1].trim()) {
            return { line: piped[1].trim(), paged: true };
        }

        var reader = /^\s*(less|more)\s+(\S.*)$/i.exec(line);

        if (reader) {
            return { line: "cat " + reader[2].trim(), paged: true };
        }

        return { line: line, paged: false };
    }

    /** Les lignes montrées après une page de plus, sans dépasser la fin. */
    function nextPage(shown, total, page) {
        return Math.min(shown + page, total);
    }

    /** Où en est le pagineur, comme « --More--(40%) ». */
    function percentOf(shown, total) {
        return Math.floor(shown * 100 / total);
    }

    var shell = {
        expand: expand,
        nameOf: nameOf,
        nextWords: nextWords,
        matching: matching,
        commonPrefix: commonPrefix,
        columns: columns,
        pagerOf: pagerOf,
        nextPage: nextPage,
        percentOf: percentOf,
    };

    // Dans le navigateur, un global que console.js lit ; sous Node, un module que les tests
    // chargent. Ni bundler ni package.json : le fichier est servi tel qu'il est écrit.
    if (typeof module === "object" && module.exports) {
        module.exports = shell;
    } else {
        root.DrangitShell = shell;
    }
})(this);
