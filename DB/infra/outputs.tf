output "dynamodb_historico_producao_nome" {
  value = aws_dynamodb_table.historico_producao.name
}

output "dynamodb_historico_producao_arn" {
  value = aws_dynamodb_table.historico_producao.arn
}
