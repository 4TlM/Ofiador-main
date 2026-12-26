import React, { useState } from "react";
import { QRCodeSVG } from "qrcode.react";
import { TrashIcon } from "@heroicons/react/24/outline";
import Button from "./ui/Button";
import Modal from "./ui/Modal";

const formatCurrency = (value) =>
  new Intl.NumberFormat("pt-BR", {
    style: "currency",
    currency: "BRL",
  }).format(value || 0);

const formatDate = (value) => {
  const date = new Date(value);
  return Number.isNaN(date.getTime())
    ? "Data não informada"
    : date.toLocaleString("pt-BR");
};

const formatPaymentMethod = (cupom) => {
  if (!cupom.pagaNaCompra) return "A PRAZO";

  const methods = {
    dinheiro: "DINHEIRO",
    pix: "PIX",
    cartao_credito: "CARTÃO DE CRÉDITO",
    cartao_debito: "CARTÃO DE DÉBITO",
    transferencia: "TRANSFERÊNCIA",
  };
  const method = cupom.metodoPagamento?.trim();

  return methods[method?.toLowerCase()] || method?.toUpperCase() || "PAGO";
};

const getCupomUrl = (token) => {
  const configuredBaseUrl = import.meta.env.VITE_PUBLIC_APP_URL?.trim();
  const baseUrl = (configuredBaseUrl || window.location.origin).replace(/\/+$/, "");
  return `${baseUrl}/cupom/${encodeURIComponent(token)}`;
};

const buildWhatsAppMessage = (cupom, url) => {
  const items = cupom.itens
    .map(
      (item) =>
        `${item.quantidade}x ${item.descricao} - ${formatCurrency(item.total)}`
    )
    .join("\n");

  return [
    `CUPOM NÃO FISCAL - ${cupom.empresa}`,
    `Venda: ${cupom.idCompra}`,
    `Data: ${formatDate(cupom.dataCompra)}`,
    `Cliente: ${cupom.nomeNoCupom}`,
    items,
    `Total: ${formatCurrency(cupom.valorTotal)}`,
    `Pagamento: ${formatPaymentMethod(cupom)}`,
    `Acesse o cupom: ${url}`,
  ]
    .filter(Boolean)
    .join("\n");
};

const CupomConteudo = ({ cupom }) => (
  <article id="cupom-print-area" className="cupom-print-area">
    {cupom.cancelada && (
      <p className="mb-3 rounded border-2 border-red-600 p-2 text-center font-bold text-red-700">
        VENDA CANCELADA
      </p>
    )}
    <header className="text-center">
      <p className="font-bold uppercase">{cupom.empresa}</p>
      {cupom.enderecoEmpresa && <p>{cupom.enderecoEmpresa}</p>}
      <p>Tel: {cupom.telefoneEmpresa || "Não informado"}</p>
      <p>CNPJ: {cupom.cnpjEmpresa || "Não informado"}</p>
      <p>DATA: {formatDate(cupom.dataCompra)}</p>
      <p>N Venda: {cupom.idCompra}</p>
      <p className="font-semibold">CUPOM NÃO FISCAL</p>
    </header>

    <div className="my-2 border-t border-dashed border-gray-500" />

    <table className="w-full table-fixed text-left">
      <colgroup>
        <col className="w-[42%]" />
        <col className="w-[12%]" />
        <col className="w-[23%]" />
        <col className="w-[23%]" />
      </colgroup>
      <thead>
        <tr className="border-b border-dashed border-gray-500">
          <th className="pb-1 pr-1 font-medium">Descrição</th>
          <th className="pb-1 text-center font-medium">Qtde</th>
          <th className="pb-1 text-right font-medium">V.Unit.</th>
          <th className="pb-1 text-right font-medium">Total</th>
        </tr>
      </thead>
      <tbody>
        {cupom.itens.map((item, index) => (
          <tr key={`${item.descricao}-${index}`}>
            <td className="break-words py-1 pr-1">{item.descricao}</td>
            <td className="py-1 text-center">{item.quantidade}</td>
            <td className="py-1 text-right">{formatCurrency(item.valorUnitario)}</td>
            <td className="py-1 text-right">{formatCurrency(item.total)}</td>
          </tr>
        ))}
      </tbody>
    </table>

    <div className="my-2 border-t border-dashed border-gray-500" />

    <div className="space-y-0.5">
      <CupomLinha label="Total" value={formatCurrency(cupom.valorTotal)} bold />
      <CupomLinha label="Entrada" value={formatCurrency(cupom.entrada)} />
      <CupomLinha label="Acréscimo" value={formatCurrency(cupom.acrescimo)} />
      <CupomLinha label="N de Parcelas" value={cupom.parcelas} />
      <CupomLinha label="Restante" value={formatCurrency(cupom.restante)} />
    </div>

    <div className="my-2 border-t border-dashed border-gray-500" />

    <div className="space-y-0.5">
      <CupomLinha label="Pagamento:" value={formatPaymentMethod(cupom)} />
      <CupomLinha label="Atendente:" value={cupom.atendente || "ADMIN"} />
      <CupomLinha label="Cliente:" value={cupom.nomeNoCupom || cupom.cliente} />
      {cupom.documentoCliente && (
        <CupomLinha label="Documento:" value={cupom.documentoCliente} />
      )}
      <CupomLinha
        label="Endereço:"
        value={cupom.enderecoCliente || "Não declarado"}
      />
      <CupomLinha label="Bairro:" value="Não declarado" />
    </div>

    <div className="my-2 border-t border-dashed border-gray-500" />

    <p>OBS:</p>
    <p className="text-center">
      AGRADECEMOS PELA SUA PREFERÊNCIA
      <br />
      ***************Volte Sempre***************
    </p>
  </article>
);

const CupomLinha = ({ label, value, bold = false }) => (
  <div className={`flex justify-between gap-2 ${bold ? "font-bold" : ""}`}>
    <span>{label}</span>
    <span className="text-right">{value}</span>
  </div>
);

const CupomAcoes = ({
  cupom,
  editable,
  products,
  isSaving,
  onEditStart,
  onSave,
  onCancelSale,
}) => {
  const [editing, setEditing] = useState(false);
  const [confirmingCancel, setConfirmingCancel] = useState(false);
  const [nomeNoCupom, setNomeNoCupom] = useState(cupom.nomeNoCupom || "");
  const [itens, setItens] = useState(cupom.itens || []);
  const [confirmouAjuste, setConfirmouAjuste] = useState(false);
  const url = getCupomUrl(cupom.cupomToken);
  const totalOriginal = Number(cupom.valorTotal) || 0;
  const totalEditado = Math.round(
    itens.reduce(
      (total, item) =>
        total + Number(item.quantidade) * Number(item.valorUnitario),
      0
    ) * 100
  ) / 100;
  const diferencaTotal = Math.round((totalEditado - totalOriginal) * 100) / 100;
  const localOnlyUrl = ["localhost", "127.0.0.1"].includes(
    new URL(url).hostname
  );

  const adicionarProduto = (produto) => {
    setItens((atuais) => {
      const existente = atuais.find((item) => item.idProduto === produto.idProduto);
      const quantidadeAtual = existente?.quantidade || 0;
      const quantidadeOriginal =
        cupom.itens.find((item) => item.idProduto === produto.idProduto)
          ?.quantidade || 0;
      if (quantidadeAtual >= produto.estoque + quantidadeOriginal) return atuais;
      if (existente) {
        return atuais.map((item) =>
          item.idProduto === produto.idProduto
            ? { ...item, quantidade: item.quantidade + 1 }
            : item
        );
      }
      return [
        ...atuais,
        {
          idProduto: produto.idProduto,
          descricao: produto.nome,
          quantidade: 1,
          valorUnitario: produto.preco,
          total: produto.preco,
        },
      ];
    });
  };

  const salvarEdicao = async () => {
    if (itens.length === 0 || itens.some((item) => item.quantidade < 1)) return;
    if (diferencaTotal !== 0 && !confirmouAjuste) return;
    const nomeFinal = nomeNoCupom.trim() || cupom.cliente;
    try {
      await onSave({
        nomeNoCupom: nomeFinal,
        itens: itens.map((item) => ({
          idProduto: item.idProduto,
          quantidade: Number(item.quantidade),
          precoUnitario: Number(item.valorUnitario),
        })),
      });
      setNomeNoCupom(nomeFinal);
      setEditing(false);
    } catch {
      return;
    }
  };

  const cancelarVenda = async () => {
    await onCancelSale();
    setConfirmingCancel(false);
  };

  const compartilharWhatsApp = () => {
    const message = buildWhatsAppMessage(cupom, url);
    window.open(
      `https://wa.me/?text=${encodeURIComponent(message)}`,
      "_blank",
      "noopener,noreferrer"
    );
  };

  return (
    <aside className="cupom-screen-content space-y-4">
      {editable && !cupom.cancelada && editing && (
        <div className="space-y-3 rounded-lg border border-gray-200 p-3">
          <label className="block text-sm font-medium text-gray-700">
            Nome no cupom
            <input
              className="input mt-1"
              value={nomeNoCupom}
              onChange={(event) => setNomeNoCupom(event.target.value)}
              maxLength={120}
            />
          </label>
          <div className="max-h-56 space-y-2 overflow-y-auto">
            {itens.map((item) => {
              const produto = products.find(
                (available) => available.idProduto === item.idProduto
              );
              const quantidadeOriginal =
                cupom.itens.find((original) => original.idProduto === item.idProduto)
                  ?.quantidade || 0;
              const maxQuantidade =
                (produto?.estoque || 0) + quantidadeOriginal;
              return (
                <div key={item.idProduto} className="grid grid-cols-[1fr_64px_90px_32px] items-center gap-2">
                  <span className="truncate text-xs">{item.descricao}</span>
                  <input
                    className="input px-1 text-center"
                    type="number"
                    min="1"
                    max={maxQuantidade}
                    aria-label={`Quantidade de ${item.descricao}`}
                    value={item.quantidade}
                    onChange={(event) =>
                      setItens((current) =>
                        current.map((line) =>
                          line.idProduto === item.idProduto
                            ? { ...line, quantidade: Number(event.target.value) }
                            : line
                        )
                      )
                    }
                  />
                  <input
                    className="input px-1 text-right"
                    type="number"
                    min="0.01"
                    step="0.01"
                    aria-label={`Preço unitário de ${item.descricao}`}
                    value={item.valorUnitario}
                    onChange={(event) =>
                      setItens((current) =>
                        current.map((line) =>
                          line.idProduto === item.idProduto
                            ? { ...line, valorUnitario: Number(event.target.value) }
                            : line
                        )
                      )
                    }
                  />
                  <button
                    type="button"
                    aria-label={`Remover ${item.descricao}`}
                    onClick={() =>
                      setItens((current) =>
                        current.filter((line) => line.idProduto !== item.idProduto)
                      )
                    }
                    className="text-red-600 hover:text-red-800"
                  >
                    <TrashIcon className="h-5 w-5" />
                  </button>
                </div>
              );
            })}
          </div>
          <label className="block text-xs font-medium text-gray-700">
            Adicionar produto
            <select
              className="input mt-1"
              value=""
              onChange={(event) => {
                const produto = products.find(
                  (available) =>
                    available.idProduto === Number(event.target.value)
                );
                if (produto) adicionarProduto(produto);
              }}
            >
              <option value="">Selecione um produto do catálogo</option>
              {products.map((produto) => (
                <option key={produto.idProduto} value={produto.idProduto}>
                  {produto.nome} · {formatCurrency(produto.preco)}
                </option>
              ))}
            </select>
          </label>
          <div className="flex justify-between border-t pt-2 text-sm font-semibold">
            <span>Novo total</span>
            <span>{formatCurrency(totalEditado)}</span>
          </div>
          {diferencaTotal !== 0 && (
            <label className="flex items-start gap-2 text-xs text-amber-800">
              <input
                type="checkbox"
                checked={confirmouAjuste}
                onChange={(event) => setConfirmouAjuste(event.target.checked)}
              />
              Confirme que a diferença de {formatCurrency(Math.abs(diferencaTotal))}
              {" "}foi recebida ou devolvida. O sistema atualizará o valor registrado;
              a movimentação do dinheiro deve ser feita manualmente.
            </label>
          )}
          <div className="flex justify-end gap-2">
            <Button
              variant="outline"
              size="sm"
              onClick={() => setEditing(false)}
              disabled={isSaving}
            >
              Voltar
            </Button>
            <Button
              size="sm"
              onClick={salvarEdicao}
              isLoading={isSaving}
              disabled={
                itens.length === 0 ||
                itens.some(
                  (item) =>
                    !Number.isInteger(Number(item.quantidade)) ||
                    Number(item.quantidade) < 1 ||
                    !Number.isFinite(Number(item.valorUnitario)) ||
                    Number(item.valorUnitario) <= 0
                ) ||
                (diferencaTotal !== 0 && !confirmouAjuste)
              }
            >
              Salvar alterações
            </Button>
          </div>
        </div>
      )}
      {editable && !cupom.cancelada && !editing && (
        <div className="rounded-lg border border-blue-200 bg-blue-50 p-3">
          <p className="mb-2 text-xs font-semibold uppercase text-blue-900">
            Ações da venda
          </p>
          <div className="flex flex-wrap justify-end gap-2">
            <Button
              variant="outline"
              disabled={isSaving}
              onClick={async () => {
                const productsLoaded = await onEditStart();
                if (productsLoaded) setEditing(true);
              }}
            >
              Editar venda
            </Button>
            {!confirmingCancel ? (
              <Button
                variant="danger"
                onClick={() => setConfirmingCancel(true)}
                disabled={isSaving}
              >
                Cancelar venda
              </Button>
            ) : (
              <div className="w-full rounded border border-red-200 bg-red-50 p-3">
                <p className="text-sm text-red-800">
                  Cancelar a venda, estornar o pagamento registrado e repor o estoque?
                </p>
                <p className="mt-1 text-xs text-red-700">
                  A devolução do dinheiro ao cliente deve ser feita manualmente.
                </p>
                <div className="mt-3 flex justify-end gap-2">
                  <Button
                    variant="outline"
                    size="sm"
                    onClick={() => setConfirmingCancel(false)}
                    disabled={isSaving}
                  >
                    Voltar
                  </Button>
                  <Button
                    variant="danger"
                    size="sm"
                    onClick={cancelarVenda}
                    isLoading={isSaving}
                  >
                    Confirmar cancelamento
                  </Button>
                </div>
              </div>
            )}
          </div>
        </div>
      )}
      <div className="rounded-lg border border-gray-200 p-4 text-center">
        <p className="mb-3 text-sm font-medium text-gray-700">
          Leia o QR Code para abrir este cupom no celular
        </p>
        <div className="flex justify-center">
          <QRCodeSVG value={url} size={144} level="M" />
        </div>
        <a
          href={url}
          target="_blank"
          rel="noreferrer"
          className="mt-3 block break-all text-xs text-primary-800 underline"
        >
          Abrir link do cupom
        </a>
        {localOnlyUrl && (
          <p className="mt-3 text-xs text-amber-700">
            Para abrir no celular, o Ofiador precisa estar acessível por um
            endereço da rede ou domínio, não por localhost.
          </p>
        )}
      </div>
      <div className="flex flex-wrap justify-end gap-2">
        <Button variant="outline" onClick={() => window.print()}>
          Imprimir 80 mm
        </Button>
        <Button onClick={compartilharWhatsApp}>Compartilhar pelo WhatsApp</Button>
      </div>
    </aside>
  );
};

export const CupomModal = ({
  cupom,
  onClose,
  editable = false,
  products = [],
  isSaving = false,
  onEditStart,
  onSave,
  onCancelSale,
}) => (
  <Modal
    isOpen={Boolean(cupom)}
    onClose={onClose}
    title={`Cupom não fiscal - Venda ${cupom?.idCompra ?? ""}`}
    size="xl"
    overlayClassName="cupom-modal-overlay"
    contentClassName="cupom-modal-content"
  >
    {cupom && (
      <div className="grid gap-6 md:grid-cols-[minmax(0,1fr)_220px]">
        <div className="order-first md:order-last">
          <CupomAcoes
            key={cupom.idCompra}
            cupom={cupom}
            editable={editable}
            products={products}
            isSaving={isSaving}
            onEditStart={onEditStart}
            onSave={onSave}
            onCancelSale={onCancelSale}
          />
        </div>
        <div className="order-last flex justify-center md:order-first">
          <CupomConteudo cupom={cupom} />
        </div>
      </div>
    )}
  </Modal>
);

export const CupomDigital = ({ cupom }) => (
  <main className="mx-auto min-h-screen max-w-4xl space-y-6 bg-gray-50 p-4 sm:p-8">
    <div className="grid gap-6 rounded-xl bg-white p-4 shadow-sm sm:p-6 md:grid-cols-[minmax(0,1fr)_220px]">
      <div className="flex justify-center">
        <CupomConteudo cupom={cupom} />
      </div>
      <CupomAcoes cupom={cupom} />
    </div>
  </main>
);

