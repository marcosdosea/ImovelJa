-- =====================================================================
-- ImóvelJá - Papel de administrador no Identity
-- Banco: IdentityUsers (criado pela migration do IdentityContext)
--
-- Como criar o administrador no ambiente local:
--   1. Crie o banco de usuários, se ainda não existir, no Console do
--      Gerenciador de Pacotes, dentro da pasta ImovelJaWeb:
--        dotnet ef database update --context IdentityContext
--   2. Execute a parte 1 deste script no MySQL Workbench.
--   3. Pelo sistema, crie uma conta em "Cadastrar".
--   4. Troque o e-mail na parte 2, tire os comentários e execute.
--   5. Saia e entre de novo no sistema: o papel só passa a valer no
--      próximo login.
--
-- O script pode ser executado mais de uma vez sem duplicar registros.
-- =====================================================================

USE IdentityUsers;

-- Parte 1: papel Administrador
-- O Name precisa ser igual ao usado em [Authorize(Roles = "Administrador")]
INSERT INTO AspNetRoles (Id, Name, NormalizedName, ConcurrencyStamp)
SELECT '7c0e3f4a-1b2d-4e5f-8a9b-0c1d2e3f4a5b', 'Administrador', 'ADMINISTRADOR', UUID()
WHERE NOT EXISTS (SELECT 1 FROM AspNetRoles WHERE NormalizedName = 'ADMINISTRADOR');

-- Parte 2: associa um usuário já cadastrado ao papel, pelo e-mail
-- INSERT INTO AspNetUserRoles (UserId, RoleId)
-- SELECT usuario.Id, papel.Id
-- FROM AspNetUsers usuario
-- JOIN AspNetRoles papel ON papel.NormalizedName = 'ADMINISTRADOR'
-- WHERE usuario.NormalizedEmail = UPPER('seu.email@exemplo.com')
--   AND NOT EXISTS (SELECT 1 FROM AspNetUserRoles atual
--                   WHERE atual.UserId = usuario.Id AND atual.RoleId = papel.Id);
