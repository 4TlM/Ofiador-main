import React from "react";
import { QRCodeSVG } from "qrcode.react";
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

const CupomAcoes = ({ cupom }) => {
  const url = getCupomUrl(cupom.cupomToken);
  const localOnlyUrl = ["localhost", "127.0.0.1"].includes(
    new URL(url).hostname
  );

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

export const CupomModal = ({ cupom, onClose }) => (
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
        <div className="flex justify-center">
          <CupomConteudo cupom={cupom} />
        </div>
        <CupomAcoes cupom={cupom} />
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

