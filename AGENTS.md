# Instruções para o projeto ConsultaSQL

## Publicação no GitHub exige autorização explícita

- Não envie código ou executáveis ao GitHub sem autorização explícita do usuário na conversa atual.
- Isso inclui `git push`, envio de tags, criação/publicação de releases e qualquer ação que publique uma nova versão.
- Uma autorização dada anteriormente para publicar uma versão não vale para versões futuras.
- É permitido preparar e compilar alterações localmente. Ao terminar, informe o que está pronto e aguarde autorização antes de publicar.
## Versionamento e atualização automática

- Enquanto durar a migração dos clientes, mantenha a versão interna na sequência 0.2.94, 0.2.95, etc. A próxima versão deve ser maior que a última publicada.
- AssemblyVersion, AssemblyFileVersion, AssemblyInformationalVersion, a tag e o executável da release devem usar a versão interna. O atualizador compara essa versão interna.
- Na interface, inclusive no título e em Sobre, exiba v0.0.3 • build AAAAMMDD-HHMM, com data e hora de Recife (UTC−3). A versão visual só muda quando o usuário solicitar.
- Use Set-Version.ps1 para incrementar a versão interna e gerar o horário do build. Confira a versão do executável e execute os testes antes de publicar.
- Preserve o suporte de migração do atualizador até o usuário autorizar a troca do esquema. Clientes que já usam o esquema moderno podem exigir instalação manual ao voltar para uma release interna legada.
