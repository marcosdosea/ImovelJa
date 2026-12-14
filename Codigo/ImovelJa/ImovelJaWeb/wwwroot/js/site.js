(function() {
    "use strict";

    /* Envio único: nos formulários marcados com data-envio-unico, desativa os
       botões depois do primeiro clique válido. Sem isso, um clique duplo em
       "Aprovar" manda dois pedidos, e o segundo falha porque o anúncio já foi
       validado. Se a validação recusar o envio, os botões continuam ativos. */
    function ligarEnvioUnico(formulario) {
        formulario.addEventListener("submit", function(evento) {
            if (evento.defaultPrevented || (typeof formulario.checkValidity === "function" && !formulario.checkValidity())) {
                return;
            }

            var botao = evento.submitter;

            /* Botão desativado não é enviado: o valor dele (aprovado=true ou
               false) vai num campo escondido antes de desativar. */
            if (botao && botao.name) {
                var campo = document.createElement("input");
                campo.type = "hidden";
                campo.name = botao.name;
                campo.value = botao.value;
                campo.setAttribute("data-envio-unico-copia", "");
                formulario.appendChild(campo);
            }

            formulario.querySelectorAll("button[type='submit']").forEach(function(item) {
                item.disabled = true;
            });

            if (botao) {
                botao.setAttribute("aria-busy", "true");
            }
        });
    }

    /* Ao voltar pelo histórico do navegador, a página pode vir da memória
       com os botões ainda desativados: reativa e tira o campo escondido. */
    function reativarFormularios(evento) {
        if (!evento.persisted) {
            return;
        }
        document.querySelectorAll("form[data-envio-unico]").forEach(function(formulario) {
            formulario.querySelectorAll("button[type='submit']").forEach(function(item) {
                item.disabled = false;
                item.removeAttribute("aria-busy");
            });
            formulario.querySelectorAll("input[data-envio-unico-copia]").forEach(function(item) {
                item.remove();
            });
        });
    }

    /* Cadastro em duas etapas, no mesmo formulário: a etapa 2 fica oculta
       até os campos visíveis da etapa 1 serem aceitos. Se o servidor devolver
       erro, abre a etapa que contém o campo inválido. */
    function ligarEtapas(formulario) {
        var etapas = formulario.querySelectorAll("[data-etapa]");
        var indicadores = formulario.querySelectorAll("[data-etapa-indicador]");
        if (!etapas.length) {
            return;
        }

        function etapaComErro(numero) {
            var etapa = formulario.querySelector("[data-etapa='" + numero + "']");
            if (!etapa) {
                return false;
            }

            return etapa.querySelector(".input-validation-error, .field-validation-error:not(:empty)") !== null;
        }

        function mostrar(numero, focar) {
            etapas.forEach(function(etapa) {
                etapa.hidden = etapa.getAttribute("data-etapa") !== String(numero);
            });

            indicadores.forEach(function(item) {
                var indice = Number(item.getAttribute("data-etapa-indicador"));
                var atual = indice === numero;
                item.classList.toggle("etapas__item--atual", atual);
                item.classList.toggle("etapas__item--feita", indice < numero);
                if (atual) {
                    item.setAttribute("aria-current", "step");
                } else {
                    item.removeAttribute("aria-current");
                }
            });

            if (focar) {
                var foco = formulario.querySelector("[data-etapa='" + numero + "'] input, [data-etapa='" + numero + "'] select, [data-etapa='" + numero + "'] textarea");
                if (foco) {
                    foco.focus();
                }
            }
        }

        mostrar(etapaComErro(2) && !etapaComErro(1) ? 2 : 1, false);

        var proxima = formulario.querySelector("[data-etapa-proxima]");
        if (proxima) {
            proxima.addEventListener("click", function() {
                var campos = formulario.querySelectorAll("[data-etapa='1'] input, [data-etapa='1'] select, [data-etapa='1'] textarea");
                var validador = window.jQuery ? window.jQuery(formulario).data("validator") : null;
                var primeiroInvalido = null;

                for (var i = 0; i < campos.length; i++) {
                    var valido = validador ? validador.element(campos[i]) !== false : campos[i].checkValidity();
                    if (!valido && !primeiroInvalido) {
                        primeiroInvalido = campos[i];
                    }
                }

                if (primeiroInvalido) {
                    primeiroInvalido.focus();
                    return;
                }

                mostrar(2, true);
            });
        }

        var anterior = formulario.querySelector("[data-etapa-anterior]");
        if (anterior) {
            anterior.addEventListener("click", function() {
                mostrar(1, true);
            });
        }
    }

    function iniciar() {
        document.querySelectorAll("form[data-envio-unico]").forEach(ligarEnvioUnico);
        document.querySelectorAll("form[data-etapas]").forEach(ligarEtapas);
    }

    function agendar() {
        window.setTimeout(iniciar, 0);
    }

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", agendar);
    } else {
        agendar();
    }
    /* Confirmação: nos formulários marcados com data-confirm-nome, pede
  confirmação antes de bloquear. O nome vem de um atributo, lido como
  texto puro, e nunca é montado dentro de código JavaScript. */
    function ligarConfirmacao(formulario) {
        formulario.addEventListener("submit", function(evento) {
            var nome = formulario.getAttribute("data-confirm-nome");

            if (!window.confirm("Deseja realmente bloquear o usuário " + nome + "?")) {
                evento.preventDefault();
            }
        });
    }
    window.addEventListener("pageshow", reativarFormularios);

    /* A conversa abre já no fim do histórico, na mensagem mais recente. */
    document.querySelectorAll("[data-rolar-fim]").forEach(function(painel) {
        painel.scrollTop = painel.scrollHeight;
    });
    document.querySelectorAll("form[data-confirm-nome]").forEach(ligarConfirmacao);

    /* Filtro de lista: o campo com data-filtro-lista="id da lista" mostra só
       os itens cujo data-filtro-texto contém o que foi digitado, sem diferença
       de maiúsculas e acentos. Para CPF/CNPJ, a pontuação digitada é ignorada.
       Se nenhum item combinar, aparece o aviso data-filtro-vazio da lista. */
    function normalizar(texto) {
        return texto.normalize("NFD").replace(/[\u0300-\u036f]/g, "").toLowerCase();
    }

    function ligarFiltro(campo) {
        var lista = document.getElementById(campo.getAttribute("data-filtro-lista"));
        if (!lista) {
            return;
        }

        var itens = lista.querySelectorAll("[data-filtro-texto]");
        var aviso = document.querySelector("[data-filtro-vazio='" + lista.id + "']");

        campo.addEventListener("input", function() {
            var termo = normalizar(campo.value.trim());
            var soDocumento = /^[0-9.\-\/\s]+$/.test(termo);
            var digitos = termo.replace(/[^0-9]/g, "");
            var visiveis = 0;

            itens.forEach(function(item) {
                var texto = normalizar(item.getAttribute("data-filtro-texto"));
                var combina = termo === "" ||
                    (soDocumento ? texto.indexOf(digitos) !== -1 : texto.indexOf(termo) !== -1);

                item.hidden = !combina;
                if (combina) {
                    visiveis++;
                }
            });

            if (aviso) {
                aviso.hidden = visiveis !== 0;
            }
        });
    }

    document.querySelectorAll("[data-filtro-lista]").forEach(ligarFiltro);

    /* Nome do arquivo escolhido nas caixas de envio, como a do contrato do aluguel
       (Tela_011): o campo aponta em data-arquivo-nome o id do texto que mostra o nome */
    document.querySelectorAll("input[type='file'][data-arquivo-nome]").forEach(function(campo) {
        var texto = document.getElementById(campo.getAttribute("data-arquivo-nome"));
        if (!texto) {
            return;
        }

        var original = texto.textContent;
        campo.addEventListener("change", function() {
            texto.textContent = campo.files && campo.files.length ? campo.files[0].name : original;
        });
    });

    /* Valor faltante do pagamento (Tela_012.2): acompanha o valor pago digitado.
       O campo traz o valor do aluguel em data-aluguel e o id do campo do valor
       pago em data-valor-faltante. */
    function ligarValorFaltante(faltante) {
        var valorPago = document.getElementById(faltante.getAttribute("data-valor-faltante"));
        var aluguel = parseFloat(faltante.getAttribute("data-aluguel") || "0");
        if (!valorPago || isNaN(aluguel)) {
            return;
        }

        valorPago.addEventListener("input", function() {
            var pago = parseFloat(valorPago.value);
            var resta = Math.max(0, aluguel - (isNaN(pago) ? 0 : pago));
            faltante.value = resta.toLocaleString("pt-BR", { style: "currency", currency: "BRL" });
        });
    }

    document.querySelectorAll("[data-valor-faltante]").forEach(ligarValorFaltante);

    /* Máscaras de CPF, CNPJ, telefone e CEP. No modelo, "0" é um dígito e
       "X" é uma letra ou dígito; os outros caracteres são inseridos pela
       máscara. O servidor guarda só os números (no CNPJ, letras e números). */
    function aplicarModelo(valor, modelo) {
        var resultado = "";
        var posicao = 0;
        for (var i = 0; i < modelo.length && posicao < valor.length; i++) {
            var marca = modelo.charAt(i);
            resultado += marca === "0" || marca === "X" ? valor.charAt(posicao++) : marca;
        }
        return resultado;
    }

    function somenteDigitos(texto, limite) {
        return texto.replace(/\D/g, "").slice(0, limite);
    }

    /* CNPJ alfanumérico: letras maiúsculas e números nas 12 primeiras
       posições e só números nos 2 dígitos verificadores */
    function caracteresCnpj(texto) {
        var resultado = "";
        texto.toUpperCase().replace(/[^A-Z0-9]/g, "").split("").forEach(function(caractere) {
            if (resultado.length < 12 || (resultado.length < 14 && /\d/.test(caractere))) {
                resultado += caractere;
            }
        });
        return resultado;
    }

    var mascaras = {
        "campo-cpf": function(texto) {
            return aplicarModelo(somenteDigitos(texto, 11), "000.000.000-00");
        },
        "campo-cnpj": function(texto) {
            return aplicarModelo(caracteresCnpj(texto), "XX.XXX.XXX/XXXX-00");
        },
        "campo-telefone": function(texto) {
            var numeros = somenteDigitos(texto, 11);
            return aplicarModelo(numeros, numeros.length > 10 ? "(00) 00000-0000" : "(00) 0000-0000");
        },
        "campo-cep": function(texto) {
            return aplicarModelo(somenteDigitos(texto, 8), "00000-000");
        }
    };

    function contarCaracteres(texto) {
        return texto.replace(/[^A-Za-z0-9]/g, "").length;
    }

    /* Depois de reformatar, devolve o cursor para logo após o mesmo caractere
       digitado, para a pessoa poder corrigir um número no meio do campo */
    function ligarMascara(campo, formatar) {
        campo.value = formatar(campo.value);
        campo.addEventListener("input", function() {
            var antes = contarCaracteres(formatar(campo.value.slice(0, campo.selectionStart)));
            campo.value = formatar(campo.value);

            var posicao = 0;
            for (var contados = 0; posicao < campo.value.length && contados < antes; posicao++) {
                if (contarCaracteres(campo.value.charAt(posicao)) === 1) {
                    contados++;
                }
            }
            campo.setSelectionRange(posicao, posicao);
        });
    }

    Object.keys(mascaras).forEach(function(classe) {
        document.querySelectorAll("input." + classe + ":not([readonly])").forEach(function(campo) {
            ligarMascara(campo, mascaras[classe]);
        });
    });

    /* Criar conta (Tela_003): mostra só os campos do tipo de pessoa escolhido,
       CPF e data de nascimento para pessoa física e CNPJ para jurídica, e
       troca "Nome completo" por "Nome da empresa". Sem JavaScript, todos
       aparecem e o servidor valida só os do tipo escolhido. */
    function ligarTipoPessoa(formulario) {
        var opcoes = formulario.querySelectorAll("input[name='Input.Tipo']");

        function atualizar() {
            var escolhida = formulario.querySelector("input[name='Input.Tipo']:checked");
            formulario.querySelectorAll("[data-tipo-pessoa]").forEach(function(campo) {
                campo.hidden = escolhida !== null && campo.dataset.tipoPessoa !== escolhida.value;
            });
            if (escolhida !== null) {
                formulario.querySelectorAll("[data-placeholder-f]").forEach(function(campo) {
                    campo.placeholder = escolhida.value === "J" ? campo.dataset.placeholderJ : campo.dataset.placeholderF;
                });
            }
        }

        opcoes.forEach(function(opcao) {
            opcao.addEventListener("change", atualizar);
        });
        atualizar();
    }

    document.querySelectorAll("form[data-tipo-pessoa-formulario]").forEach(ligarTipoPessoa);

    /* Janela que abre sozinha ao carregar a página, como a confirmação de
       plano ativado (Tela_005.1.1). O componente de janela é o do Bootstrap. */
    document.querySelectorAll(".modal[data-abrir-ao-carregar]").forEach(function(janela) {
        if (window.bootstrap) {
            window.bootstrap.Modal.getOrCreateInstance(janela).show();
        }
    });

    /* Fotos do anúncio (Tela_006): pré-visualização, remoção e arquivo menor para os cards.
       A miniatura é gerada antes do envio, para o card não receber a foto inteira. */
    function gerarMiniatura(arquivo) {
        return new Promise(function(resolver) {
            var url = URL.createObjectURL(arquivo);
            var imagem = new Image();

            imagem.onload = function() {
                var largura = imagem.naturalWidth || 1;
                var altura = imagem.naturalHeight || 1;
                var limite = 480;
                var escala = Math.min(1, limite / Math.max(largura, altura));
                var canvas = document.createElement("canvas");
                canvas.width = Math.max(1, Math.round(largura * escala));
                canvas.height = Math.max(1, Math.round(altura * escala));
                var contexto = canvas.getContext("2d");
                contexto.fillStyle = "#FFFFFF";
                contexto.fillRect(0, 0, canvas.width, canvas.height);
                contexto.drawImage(imagem, 0, 0, canvas.width, canvas.height);
                URL.revokeObjectURL(url);
                canvas.toBlob(function(blob) {
                    resolver(blob);
                }, "image/jpeg", 0.8);
            };

            imagem.onerror = function() {
                URL.revokeObjectURL(url);
                resolver(null);
            };

            imagem.src = url;
        });
    }

    function definirArquivos(campo, arquivos) {
        var transferencia = new DataTransfer();
        arquivos.forEach(function(arquivo) {
            if (arquivo) {
                transferencia.items.add(arquivo);
            }
        });
        campo.files = transferencia.files;
    }

    function ligarFotos(bloco) {
        var formulario = bloco.closest("form");
        var escolher = bloco.querySelector("[data-fotos-escolher]");
        var campoFotos = bloco.querySelector("[data-fotos-arquivos]");
        var campoMiniaturas = bloco.querySelector("[data-fotos-miniaturas]");
        var lista = bloco.querySelector("[data-fotos-lista]");
        if (!formulario || !escolher || !campoFotos || !campoMiniaturas || !lista) {
            return;
        }

        var novas = [];
        var pendentes = [];

        escolher.addEventListener("change", function() {
            var arquivos = escolher.files ? Array.prototype.slice.call(escolher.files) : [];
            escolher.value = "";
            arquivos.forEach(incluir);
        });

        lista.addEventListener("click", function(evento) {
            var botao = evento.target.closest("[data-foto-remover]");
            if (!botao || !lista.contains(botao)) {
                return;
            }

            var item = botao.closest("[data-foto-item]");
            if (!item) {
                return;
            }

            var indice = item.getAttribute("data-foto-nova");
            if (indice !== null) {
                var posicao = Number(indice);
                if (novas[posicao] && novas[posicao].url) {
                    URL.revokeObjectURL(novas[posicao].url);
                }
                novas[posicao] = null;
            }

            item.remove();
        });

        formulario.addEventListener("submit", function(evento) {
            if (bloco.getAttribute("data-fotos-pronto") === "true") {
                preencherEnvio();
                return;
            }

            var aguardando = pendentes.some(function(tarefa, indice) {
                return novas[indice] && !novas[indice].miniatura;
            });

            if (!aguardando) {
                preencherEnvio();
                return;
            }

            evento.preventDefault();
            evento.stopImmediatePropagation();
            Promise.all(pendentes).then(function() {
                bloco.setAttribute("data-fotos-pronto", "true");
                if (typeof formulario.requestSubmit === "function") {
                    formulario.requestSubmit();
                } else {
                    preencherEnvio();
                    formulario.submit();
                }
            });
        });

        function incluir(arquivo) {
            var indice = novas.length;
            var url = URL.createObjectURL(arquivo);
            novas.push({ arquivo: arquivo, miniatura: null, url: url });

            var item = document.createElement("li");
            item.className = "fotos__item";
            item.setAttribute("data-foto-item", "");
            item.setAttribute("data-foto-nova", String(indice));
            item.innerHTML = '<img alt="Foto selecionada"><button type="button" class="fotos__remover" data-foto-remover>Remover</button>';
            item.querySelector("img").src = url;
            lista.appendChild(item);

            pendentes.push(gerarMiniatura(arquivo).then(function(blob) {
                if (!novas[indice] || !blob) {
                    return;
                }
                novas[indice].miniatura = new File([blob], "miniatura.jpg", { type: "image/jpeg" });
            }));
        }

        function preencherEnvio() {
            var fotos = [];
            var miniaturas = [];
            novas.forEach(function(item) {
                if (!item) {
                    return;
                }
                fotos.push(item.arquivo);
                miniaturas.push(item.miniatura || new File([], "miniatura.jpg", { type: "image/jpeg" }));
            });
            definirArquivos(campoFotos, fotos);
            definirArquivos(campoMiniaturas, miniaturas);
        }
    }

    document.querySelectorAll("[data-fotos]").forEach(ligarFotos);

    /* Benefícios do plano (Tela_019.2): cada linha do campo vira um item com o
       botão de remover. O campo continua sendo o que o formulário envia; sem
       JavaScript, ele aparece e os benefícios são digitados um por linha. */
    function ligarBeneficios(editor) {
        var texto = editor.querySelector("textarea");
        var lista = editor.querySelector("[data-beneficios-lista]");
        var novo = editor.querySelector("[data-beneficio-novo]");
        var adicionar = editor.querySelector("[data-beneficio-adicionar]");
        if (!texto || !lista || !novo || !adicionar) {
            return;
        }

        function itens() {
            return texto.value.split("\n").map(function(item) {
                return item.trim();
            }).filter(function(item) {
                return item !== "";
            });
        }

        function mostrar() {
            lista.replaceChildren();
            itens().forEach(function(beneficio, posicao) {
                var item = document.createElement("li");
                item.className = "beneficios-editor__item";

                var nome = document.createElement("span");
                nome.textContent = beneficio;

                var remover = document.createElement("button");
                remover.type = "button";
                remover.className = "beneficios-editor__remover";
                remover.textContent = "×";
                remover.setAttribute("aria-label", "Remover " + beneficio);
                remover.addEventListener("click", function() {
                    var restantes = itens();
                    restantes.splice(posicao, 1);
                    texto.value = restantes.join("\n");
                    mostrar();
                });

                item.append(nome, remover);
                lista.append(item);
            });
        }

        function incluir() {
            var beneficio = novo.value.trim();
            if (beneficio === "") {
                return;
            }
            texto.value = itens().concat(beneficio).join("\n");
            novo.value = "";
            mostrar();
            novo.focus();
        }

        adicionar.addEventListener("click", incluir);
        novo.addEventListener("keydown", function(evento) {
            if (evento.key === "Enter") {
                evento.preventDefault();
                incluir();
            }
        });

        texto.hidden = true;
        mostrar();
    }

    document.querySelectorAll("[data-beneficios]").forEach(ligarBeneficios);

})();
