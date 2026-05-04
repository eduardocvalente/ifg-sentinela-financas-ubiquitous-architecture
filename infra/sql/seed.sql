-- Dados de exemplo para demonstracao (ASCII-safe)

INSERT INTO empresas (cnpj, razao_social, saldo_conta, saldo_comprometido, device_token_fcm)
VALUES
  ('12345678000195', 'Empresa Alpha Ltda',       8500.00,  3200.00, NULL),
  ('98765432000100', 'Beta Comercio ME',          450.00,  1800.00, NULL),
  ('11222333000181', 'Gamma Servicos Eireli',   25000.00,  5000.00, NULL)
ON CONFLICT DO NOTHING;

INSERT INTO pagamentos (descricao, valor, vencimento, cnpj, status)
VALUES
  ('Aluguel escritorio',    2500.00, CURRENT_DATE + 1,  '12345678000195', 'Pendente'),
  ('Conta de energia',       350.00, CURRENT_DATE + 2,  '12345678000195', 'Pendente'),
  ('Fornecedor TI',          350.00, CURRENT_DATE + 5,  '12345678000195', 'Pendente'),
  ('Salarios',              3000.00, CURRENT_DATE + 10, '12345678000195', 'Pendente'),
  ('Internet corporativa',   150.00, CURRENT_DATE - 5,  '12345678000195', 'Pago'),
  ('Parcela financiamento',  800.00, CURRENT_DATE,      '98765432000100', 'Pendente'),
  ('Nota fiscal fornecedor', 600.00, CURRENT_DATE + 1,  '98765432000100', 'Pendente'),
  ('Servico contabil',       400.00, CURRENT_DATE + 3,  '98765432000100', 'Pendente'),
  ('Fornecedor principal',  4000.00, CURRENT_DATE + 15, '11222333000181', 'Pendente'),
  ('Software ERP',          1000.00, CURRENT_DATE + 20, '11222333000181', 'Pendente')
ON CONFLICT DO NOTHING;

INSERT INTO historico_situacoes (cnpj, nivel, mensagem, registrado_em)
VALUES
  ('12345678000195', 'Alerta',  '2 pagamento(s) vencendo nos proximos 2 dias uteis',         NOW()),
  ('98765432000100', 'Critico', 'Saldo R$ 450,00 insuficiente para pagamentos de R$ 800,00', NOW()),
  ('11222333000181', 'Normal',  'Situacao estavel',                                           NOW());

INSERT INTO outbox_mensagens (id, topico, payload, criado_em, publicado_em)
VALUES
  (
    gen_random_uuid(),
    'financeiro/alerta/12345678000195',
    '{"Cnpj":"12345678000195","Nivel":"Alerta","Mensagem":"2 pagamento(s) vencendo nos proximos 2 dias uteis","Momento":"2026-05-02T12:00:00.0000000Z"}',
    NOW(),
    NULL
  ),
  (
    gen_random_uuid(),
    'financeiro/alerta/98765432000100',
    '{"Cnpj":"98765432000100","Nivel":"Critico","Mensagem":"Saldo R$ 450,00 insuficiente para pagamentos de R$ 800,00","Momento":"2026-05-02T12:00:00.0000000Z"}',
    NOW(),
    NULL
  ),
  (
    gen_random_uuid(),
    'financeiro/alerta/11222333000181',
    '{"Cnpj":"11222333000181","Nivel":"Normal","Mensagem":"Situacao estavel","Momento":"2026-05-02T12:00:00.0000000Z"}',
    NOW(),
    NULL
  );
