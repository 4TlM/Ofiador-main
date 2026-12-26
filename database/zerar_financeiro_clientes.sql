BEGIN;

DELETE FROM "Pagamentos" AS p
USING fatura AS f, "Clientes" AS c
WHERE p."IdFatura" = f.id_fatura
  AND f.id_cliente = c."IdCliente"
  AND lower(btrim(c."Nome")) NOT LIKE 'bruno leandrin%'
  AND lower(btrim(c."Nome")) NOT LIKE 'rodrigo%'
  AND lower(btrim(c."Nome")) NOT LIKE 'valdecir%';

DELETE FROM compra_parcela AS cp
USING fatura AS f, "Clientes" AS c
WHERE cp.id_fatura = f.id_fatura
  AND f.id_cliente = c."IdCliente"
  AND lower(btrim(c."Nome")) NOT LIKE 'bruno leandrin%'
  AND lower(btrim(c."Nome")) NOT LIKE 'rodrigo%'
  AND lower(btrim(c."Nome")) NOT LIKE 'valdecir%';

DELETE FROM fatura AS f
USING "Clientes" AS c
WHERE f.id_cliente = c."IdCliente"
  AND lower(btrim(c."Nome")) NOT LIKE 'bruno leandrin%'
  AND lower(btrim(c."Nome")) NOT LIKE 'rodrigo%'
  AND lower(btrim(c."Nome")) NOT LIKE 'valdecir%';

COMMIT;
