// Compilador EsquemaDSL — comportamiento del editor, resaltado de código y diagrama ER.
(function () {
    "use strict";

    // ------------------------------------------------------------------
    // Resaltado de sintaxis: se registra EsquemaDSL como lenguaje de highlight.js
    // ------------------------------------------------------------------
    if (window.hljs) {
        hljs.registerLanguage("esquemadsl", function (hljs) {
            return {
                name: "EsquemaDSL",
                keywords: {
                    keyword: "BASEDATOS TABLA INDICE EN DESCRIPCION MOTOR",
                    built_in: "PK FK UNICO NO_NULO NULO AUTOINCREMENTO DEFECTO VERIFICAR ENTRE Y EN_BORRAR EN_ACTUALIZAR CASCADA RESTRINGIR",
                    type: "ENTERO ENTERO_LARGO DECIMAL REAL TEXTO TEXTO_LARGO CARACTER BOOLEANO FECHA FECHAHORA UUID",
                    literal: "VERDADERO FALSO AHORA SQLSERVER MYSQL POSTGRESQL SQLITE"
                },
                contains: [hljs.C_LINE_COMMENT_MODE, hljs.C_BLOCK_COMMENT_MODE, hljs.QUOTE_STRING_MODE, hljs.C_NUMBER_MODE]
            };
        });
        document.querySelectorAll("pre code").forEach(function (bloque) { hljs.highlightElement(bloque); });
    }

    // ------------------------------------------------------------------
    // Editor con números de línea y marcas de error
    // ------------------------------------------------------------------
    function iniciarEditor(contenedor) {
        var texto = contenedor.querySelector(".editor-texto");
        var lineas = contenedor.querySelector(".editor-lineas");
        var errores = new Set((contenedor.dataset.errores || "").split(",").filter(Boolean).map(Number));

        function pintar() {
            var total = texto.value.split("\n").length;
            var html = "";
            for (var i = 1; i <= total; i++) {
                html += errores.has(i) ? '<span class="error">' + i + "</span>\n" : i + "\n";
            }
            lineas.innerHTML = html;
            lineas.scrollTop = texto.scrollTop;
        }

        texto.addEventListener("input", function () { errores.clear(); pintar(); });
        texto.addEventListener("scroll", function () { lineas.scrollTop = texto.scrollTop; });
        texto.addEventListener("keydown", function (e) {
            if (texto.readOnly) return;
            if (e.key === "Tab") {
                e.preventDefault();
                texto.setRangeText("    ", texto.selectionStart, texto.selectionEnd, "end");
                pintar();
            }
            if (e.key === "Enter" && (e.ctrlKey || e.metaKey) && texto.form) {
                e.preventDefault();
                texto.form.requestSubmit();
            }
        });

        contenedor.irALinea = function (numero) {
            var filas = texto.value.split("\n");
            var inicio = 0;
            for (var i = 0; i < numero - 1 && i < filas.length; i++) inicio += filas[i].length + 1;
            var fin = inicio + (filas[numero - 1] || "").length;
            var alto = parseFloat(getComputedStyle(texto).lineHeight) || 21;
            texto.focus();
            texto.setSelectionRange(inicio, fin);
            texto.scrollTop = Math.max(0, (numero - 4) * alto);
            lineas.scrollTop = texto.scrollTop;
        };

        pintar();
    }

    document.querySelectorAll(".editor-codigo").forEach(iniciarEditor);

    // Clic en un diagnóstico → seleccionar la línea en el editor.
    document.querySelectorAll(".fila-diagnostico").forEach(function (fila) {
        fila.addEventListener("click", function () {
            var editor = document.querySelector(".editor-codigo");
            if (!editor || !editor.irALinea) return;
            var detalles = editor.closest("details");
            if (detalles) detalles.open = true;
            editor.scrollIntoView({ behavior: "smooth", block: "center" });
            editor.irALinea(parseInt(fila.dataset.linea, 10));
        });
    });

    // Diagrama entidad-relación con Mermaid (se dibuja al abrir la pestaña).
    var dibujado = false;
    function dibujarDiagrama() {
        var destino = document.getElementById("diagrama-er");
        if (dibujado || !destino || !window.mermaid || !window.diagramaEr) return;
        dibujado = true;
        mermaid.initialize({ startOnLoad: false, theme: "neutral", er: { useMaxWidth: true } });
        mermaid.render("svg-diagrama-er", window.diagramaEr).then(function (r) {
            destino.innerHTML = r.svg;
        }).catch(function (e) {
            destino.innerHTML = '<p class="text-danger small">No se pudo dibujar el diagrama: ' + e + "</p>";
        });
    }
    var botonEr = document.getElementById("boton-er");
    if (botonEr) botonEr.addEventListener("shown.bs.tab", dibujarDiagrama);

    // Botones "Copiar" del código generado.
    document.querySelectorAll(".btn-copiar").forEach(function (boton) {
        boton.addEventListener("click", function () {
            var codigo = document.querySelector(boton.dataset.copiar);
            if (!codigo || !navigator.clipboard) return;
            navigator.clipboard.writeText(codigo.innerText).then(function () {
                boton.textContent = "¡Copiado!";
                setTimeout(function () { boton.textContent = "Copiar"; }, 1500);
            });
        });
    });
})();
