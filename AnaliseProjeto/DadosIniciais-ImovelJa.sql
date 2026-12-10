-- =====================================================================
-- ImóvelJá - Dados iniciais
-- Banco: ImovelJa (criado a partir do modelo do banco de dados)
--
-- Como usar no ambiente local:
--   1. Crie o banco ImovelJa a partir do modelo, se ainda não existir.
--   2. Execute este script inteiro no MySQL Workbench.
--
-- O plano Básico é obrigatório: toda conta nova começa nele, e sem ele
-- não é possível criar conta nem anunciar imóvel. Os planos pagos podem
-- ser editados depois pela tela de planos do administrador.
--
-- O script pode ser executado mais de uma vez sem duplicar registros.
-- =====================================================================

USE ImovelJa;
SET NAMES utf8mb4;

-- Planos de anúncio
-- O nome "Básico" é usado pelo sistema para encontrar o plano gratuito
INSERT INTO plano (nome, valor, limiteImoveisAnunciados, beneficios, status)
SELECT 'Básico', 0.00, 1, 'Anuncie 1 imóvel\nAnúncio de venda ou aluguel\nChat com interessados', 'A'
WHERE NOT EXISTS (SELECT 1 FROM plano WHERE nome = 'Básico');

INSERT INTO plano (nome, valor, limiteImoveisAnunciados, beneficios, status)
SELECT 'Profissional', 49.00, 10, 'Anúncio com fotos\nAté 10 imóveis anunciados\nGestão de aluguéis e pagamentos', 'A'
WHERE NOT EXISTS (SELECT 1 FROM plano WHERE nome = 'Profissional');

INSERT INTO plano (nome, valor, limiteImoveisAnunciados, beneficios, status)
SELECT 'Imobiliária', 149.00, 1000000, 'Anúncio com fotos\nImóveis ilimitados\nGestão de aluguéis e pagamentos', 'A'
WHERE NOT EXISTS (SELECT 1 FROM plano WHERE nome = 'Imobiliária');

-- Contas criadas antes do plano Básico automático: recebem a assinatura
-- gratuita, como as contas novas. Inquilinos sem conta (sem e-mail) ficam de fora
INSERT INTO assinatura (dataContratacao, dataProximaCobranca, status, idPessoa, idPlano)
SELECT CURDATE(), DATE_ADD(CURDATE(), INTERVAL 1 MONTH), 'A', pessoa.id, plano.id
FROM pessoa
JOIN plano ON plano.nome = 'Básico'
WHERE pessoa.email IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM assinatura WHERE assinatura.idPessoa = pessoa.id);
