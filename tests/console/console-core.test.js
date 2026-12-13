// Les calculs du prompt, sans navigateur (ADR-0014). Lancer : node --test "tests/console/*.test.js"
"use strict";

const { test } = require("node:test");
const assert = require("node:assert/strict");
const shell = require("../../src/Drangit.Web/wwwroot/console-core.js");

const history = ["help", "ls --demo", "cd huffman", "cat README.md"];

test("!! rappelle la dernière commande", () => {
    assert.equal(shell.expand("!!", history), "cat README.md");
});

test("!N rappelle la commande de numéro N, en comptant depuis 1", () => {
    assert.equal(shell.expand("!2", history), "ls --demo");
});

test("!-N rappelle la Nième avant la dernière", () => {
    assert.equal(shell.expand("!-2", history), "cd huffman");
});

test("!préfixe rappelle la dernière commande qui commence ainsi", () => {
    assert.equal(shell.expand("!ls", history), "ls --demo");
});

test("ce qui suit le désignateur est gardé", () => {
    assert.equal(shell.expand("!! --topic=unity", ["ls"]), "ls --topic=unity");
});

test("un désignateur qui ne désigne rien rend null : bash répond « event not found »", () => {
    assert.equal(shell.expand("!zz", history), null);
    assert.equal(shell.expand("!9", history), null);
});

test("une ligne sans désignateur reste telle quelle", () => {
    assert.equal(shell.expand("ls", history), "ls");
    assert.equal(shell.expand("!", history), "!");
});

test("le début commun ignore la casse et garde celle du premier mot", () => {
    assert.equal(shell.commonPrefix(["README.md", "readme-old"]), "README");
    assert.equal(shell.commonPrefix(["drangit", "drangohtsgames"]), "drang");
});

test("les colonnes se lisent de haut en bas, sur 80 caractères", () => {
    const words = ["alpha", "beta", "gamma", "delta", "epsilon"];

    // Neuf caractères par colonne (le plus long mot et deux espaces) : huit colonnes
    // tiendraient, une seule ligne suffit.
    assert.equal(shell.columns(words), "alpha    beta     gamma    delta    epsilon");
});

test("au-delà d'une ligne, les colonnes se remplissent de haut en bas", () => {
    const words = Array.from({ length: 10 }, (_, index) => "nom-numero-" + String(index).padStart(2, "0"));

    // Quinze caractères par colonne : cinq par ligne, donc deux lignes.
    const lines = shell.columns(words).split("\n");

    assert.equal(lines.length, 2);
    assert.ok(lines[0].startsWith("nom-numero-00  nom-numero-02"));
    assert.ok(lines[1].startsWith("nom-numero-01  nom-numero-03"));
});

test("une ligne désigne sa sortie par elle-même entière, puis par son premier mot", () => {
    const outputs = ["apt", "apt moo", "uname"];
    const has = (name) => outputs.includes(name);

    assert.equal(shell.nameOf("apt moo", has, {}), "apt moo");
    assert.equal(shell.nameOf("  UNAME   -a ", has, {}), "uname");
    assert.equal(shell.nameOf("", has, {}), "");
});

test("un alias désigne la commande qu'il remplace", () => {
    assert.equal(shell.nameOf("cls", () => false, { cls: "clear" }), "clear");
});

test("les sorties se complètent mot à mot", () => {
    const names = ["man ls", "man find", "ls --help", "cat readme.md", "help"];

    assert.deepEqual(shell.nextWords(names, ""), ["man", "man", "ls", "cat", "help"]);
    assert.deepEqual(shell.nextWords(names, "man"), ["ls", "find"]);
    assert.deepEqual(shell.nextWords(names, "MAN"), ["ls", "find"]);
    assert.deepEqual(shell.nextWords(names, "man ls"), []);
});

test("les propositions gardent celles qui commencent par le mot, une fois chacune, casse comprise", () => {
    const pool = ["README.md", "readme.md", "LICENSE", "drangit", "README.md"];

    assert.deepEqual(shell.matching(pool, "rea"), ["README.md"]);
    assert.deepEqual(shell.matching(pool, "L"), ["LICENSE"]);
});

test("un pagineur en fin de ligne est retiré, et signalé", () => {
    assert.deepEqual(shell.pagerOf("man ls | less"), { line: "man ls", paged: true });
    assert.deepEqual(shell.pagerOf("help|more"), { line: "help", paged: true });
    assert.deepEqual(shell.pagerOf("less README.md"), { line: "cat README.md", paged: true });
    assert.deepEqual(shell.pagerOf("help"), { line: "help", paged: false });
    assert.deepEqual(shell.pagerOf("less"), { line: "less", paged: false });
});

test("le pagineur avance d'un écran, sans dépasser la fin", () => {
    assert.equal(shell.nextPage(10, 50, 10), 20);
    assert.equal(shell.nextPage(45, 50, 10), 50);
});

test("le pagineur dit où l'on en est, en pour cent", () => {
    assert.equal(shell.percentOf(20, 50), 40);
    assert.equal(shell.percentOf(1, 3), 33);
});
