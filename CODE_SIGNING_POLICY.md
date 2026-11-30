# Code signing policy (política de assinatura de código)

Free code signing provided by [SignPath.io](https://about.signpath.io), certificate by [SignPath Foundation](https://signpath.org).

O `DecRad.exe` publicado neste repositório e nas [releases](https://github.com/ixdarlan/SimuladorDecRad/releases) é assinado pela SignPath Foundation, que oferece assinatura gratuita a projetos de código aberto. No Windows, o editor do programa aparece como **SignPath Foundation**.

## Como cada versão é assinada

- O executável é compilado pelo GitHub Actions, em máquinas hospedadas pelo GitHub, a partir do código deste repositório ([`build-exe.yml`](.github/workflows/build-exe.yml)). Nenhum binário compilado fora da CI é assinado.
- Antes de assinar, a CI roda os testes automáticos e abre o programa passando por todas as abas (`DecRad.exe --capturas`).
- O pedido de assinatura vai para a SignPath e só é aprovado por quem tem o papel de aprovador abaixo.
- Só o `DecRad.exe`, com nome de produto `DecRad`, é assinado. O projeto não usa bibliotecas de terceiros; as fontes B612 (licença SIL OFL) são embutidas como dados.

## Papéis da equipe

| Papel | Membros |
|---|---|
| Autores (committers) | [@ixdarlan](https://github.com/ixdarlan) |
| Revisores | [@ixdarlan](https://github.com/ixdarlan) |
| Aprovadores | [@ixdarlan](https://github.com/ixdarlan) |

Todos os membros usam autenticação em dois fatores no GitHub e na SignPath.

## Privacidade

This program will not transfer any information to other networked systems unless specifically requested by the user or the person installing or operating it.

O DecRad não acessa a internet. A única exceção é o botão "Abrir o repositório", na janela Sobre, que abre esta página no navegador quando o usuário clica nele. As preferências (tema e última pasta usada) ficam só no computador, em `%APPDATA%\DecRad`.
