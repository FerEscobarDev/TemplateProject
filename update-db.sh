#!/bin/bash
echo "Aplicando migraciones a la base de datos..."
dotnet ef database update \
  --project ./src/Infrastructure \
  --startup-project ./src/Presentation/TemplateProjectApi \
  --context ApplicationDbContext
