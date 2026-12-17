# DevelopmentPrinciples

Todas as implementações respeitam os princípios abaixo, além dos limites de [Architecture.md](Architecture.md).

## YAGNI

Implementar somente o necessário para o requisito atual. Não antecipar funcionalidades nem pontos de extensão sem uso.

## KISS

Priorizar a solução mais simples que atenda ao requisito.

## DRY

Evitar duplicação de regra de negócio, sem abstrações prematuras: extrair só quando a repetição existir de fato e representar a mesma regra.

## Single Responsibility

Cada classe tem uma única razão para mudar.

## Separation of Concerns

Manter apresentação, orquestração, regras de negócio e acesso a dados em camadas distintas.

## Soluções simples

Preferir código direto, com baixo acoplamento e testável de forma independente. Padrão, abstração, interface, camada ou biblioteca nova exige justificativa técnica.
