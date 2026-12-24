import React, { useEffect, useMemo, useRef, useState } from "react";
import api from "../services/api";
import toast from "react-hot-toast";
import Select from "react-select";
import {
  Barcode,
  CreditCard,
  Minus,
  Plus,
  Trash2,
} from "lucide-react";
import Button from "../components/ui/Button";
import Card, { CardBody, CardHeader } from "../components/ui/Card";

const Pdv = () => {
  const [clientes, setClientes] = useState([]);
  const [empresas, setEmpresas] = useState([]);
  const [cliente, setCliente] = useState(null);
  const [semCadastro, setSemCadastro] = useState(false);
  const [empresaSemCadastro, setEmpresaSemCadastro] = useState("");
  const [produtos, setProdutos] = useState([]);
  const [carrinho, setCarrinho] = useState([]);
  const [codigoBarras, setCodigoBarras] = useState("");
  const [modoPagamento, setModoPagamento] = useState("conta");
  const [metodoPagamento, setMetodoPagamento] = useState("dinheiro");
  const [parcelas, setParcelas] = useState("1");
  const [dataPrimeiroVencimento, setDataPrimeiroVencimento] = useState("");
  const [buscaProduto, setBuscaProduto] = useState("");
  const [salvando, setSalvando] = useState(false);
  const codigoRef = useRef(null);
  const idEmpresaAtiva = semCadastro
    ? empresaSemCadastro
    : cliente?.idEmpresa || "";

  useEffect(() => {
    api.get("/cliente")
      .then((response) => setClientes(response.data))
      .catch(() => toast.error("Erro ao carregar clientes"));

    api.get("/empresa")
      .then((response) => setEmpresas(response.data))
      .catch(() => toast.error("Erro ao carregar empresas"));
  }, []);

  useEffect(() => {
    if (!idEmpresaAtiva) {
      return;
    }

    let cancelado = false;
    api.get("/produtos", { params: { idEmpresa: idEmpresaAtiva } })
      .then((response) => {
        if (!cancelado) setProdutos(response.data);
      })
      .catch(() => toast.error("Erro ao carregar produtos da empresa"));
    return () => {
      cancelado = true;
    };
  }, [idEmpresaAtiva]);

  const total = useMemo(
    () => carrinho.reduce((sum, item) => sum + item.preco * item.quantidade, 0),
    [carrinho]
  );

  const formatCurrency = (value) =>
    new Intl.NumberFormat("pt-BR", {
      style: "currency",
      currency: "BRL",
    }).format(value || 0);

  const adicionarProduto = (produto) => {
    setCarrinho((atual) => {
      const existente = atual.find((item) => item.idProduto === produto.idProduto);
      const quantidadeAtual = existente?.quantidade || 0;
      if (quantidadeAtual >= produto.estoque) {
        toast.error(`Estoque insuficiente para ${produto.nome}`);
        return atual;
      }

      if (existente) {
        return atual.map((item) =>
          item.idProduto === produto.idProduto
            ? { ...item, quantidade: item.quantidade + 1 }
            : item
        );
      }
      return [...atual, { ...produto, quantidade: 1 }];
    });
  };

  const lerCodigoBarras = (event) => {
    if (event.key !== "Enter") return;
    event.preventDefault();
    const codigo = codigoBarras.trim();
    if (!codigo) return;
    if (!idEmpresaAtiva) {
      toast.error("Selecione um cliente ou uma empresa antes de ler os produtos");
      setCodigoBarras("");
      return;
    }

    const produto = produtos.find((item) => item.codigoBarras === codigo);
    if (!produto) {
      toast.error(`Código ${codigo} não encontrado no catálogo`);
    } else {
      adicionarProduto(produto);
    }
    setCodigoBarras("");
    requestAnimationFrame(() => codigoRef.current?.focus());
  };

  const alterarQuantidade = (idProduto, delta) => {
    setCarrinho((atual) =>
      atual
        .map((item) => {
          if (item.idProduto !== idProduto) return item;
          const quantidade = item.quantidade + delta;
          if (quantidade > item.estoque) {
            toast.error(`Estoque disponível: ${item.estoque}`);
            return item;
          }
          return { ...item, quantidade };
        })
        .filter((item) => item.quantidade > 0)
    );
  };

  const alterarTipoVenda = (vendaSemCadastro) => {
    setSemCadastro(vendaSemCadastro);
    setCliente(null);
    setCarrinho([]);
    setProdutos([]);
    setModoPagamento(vendaSemCadastro ? "agora" : "conta");
    if (!vendaSemCadastro) {
      setParcelas("1");
      setDataPrimeiroVencimento("");
    }
  };

  const finalizarVenda = async () => {
    if (!semCadastro && !cliente) {
      toast.error("Selecione um cliente");
      return;
    }
    if (semCadastro && !empresaSemCadastro) {
      toast.error("Selecione a empresa da venda");
      return;
    }
    if (semCadastro && modoPagamento !== "agora") {
      toast.error("Venda sem cadastro só pode ser paga na hora");
      return;
    }
    if (carrinho.length === 0) {
      toast.error("Adicione pelo menos um produto");
      return;
    }

    const empresaVendaId = Number(idEmpresaAtiva);
    const vendaSemCadastro = semCadastro;
    setSalvando(true);
    try {
      const response = await api.post("/pdv/vendas", {
        idCliente: cliente?.idCliente ?? null,
        itens: carrinho.map((item) => ({
          idProduto: item.idProduto,
          quantidade: item.quantidade,
        })),
        pagarAgora: modoPagamento === "agora",
        metodoPagamento: modoPagamento === "agora" ? metodoPagamento : "",
        parcelas: Number(parcelas),
        dataPrimeiroVencimento: dataPrimeiroVencimento || null,
      });

      toast.success(
        `Venda #${response.data.idCompra} registrada: ${formatCurrency(response.data.valorTotal)}`
      );
      setCarrinho([]);
      const atualizado = await api.get("/produtos", {
        params: { idEmpresa: empresaVendaId },
      });
      setProdutos(atualizado.data);
      if (!vendaSemCadastro) {
        setCliente(null);
        setModoPagamento("conta");
        setParcelas("1");
        setDataPrimeiroVencimento("");
      }
    } catch (error) {
      toast.error(error.response?.data?.erro || "Erro ao registrar venda");
      if (empresaVendaId) {
        const atualizado = await api.get("/produtos", {
          params: { idEmpresa: empresaVendaId },
        });
        setProdutos(atualizado.data);
      }
    } finally {
      setSalvando(false);
    }
  };

  const produtosFiltrados = produtos.filter((produto) =>
    `${produto.nome} ${produto.codigoBarras}`
      .toLowerCase()
      .includes(buscaProduto.toLowerCase())
  );

  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-2xl font-bold text-gray-900">PDV — Nova venda</h1>
        <p className="mt-1 text-sm text-gray-500">
          Leia o código de barras com o leitor USB ou selecione os produtos do catálogo.
        </p>
      </div>

      <Card>
        <CardHeader>
          <h2 className="text-lg font-semibold text-primary-800">Cliente e leitor</h2>
        </CardHeader>
        <CardBody className="grid grid-cols-1 gap-5 md:grid-cols-2">
          <div>
            <div className="mb-3 flex flex-wrap gap-4">
              <label className="flex items-center gap-2">
                <input
                  type="radio"
                  name="tipoVenda"
                  checked={!semCadastro}
                  onChange={() => alterarTipoVenda(false)}
                />
                Cliente cadastrado
              </label>
              <label className="flex items-center gap-2">
                <input
                  type="radio"
                  name="tipoVenda"
                  checked={semCadastro}
                  onChange={() => alterarTipoVenda(true)}
                />
                Venda sem cadastro (à vista)
              </label>
            </div>
            {semCadastro ? (
              <>
                <label className="input-label">Empresa da venda *</label>
                <select
                  className="input"
                  value={empresaSemCadastro}
                  onChange={(event) => {
                    setEmpresaSemCadastro(event.target.value);
                    setCarrinho([]);
                    setProdutos([]);
                    requestAnimationFrame(() => codigoRef.current?.focus());
                  }}
                  required
                >
                  <option value="">Selecione uma empresa</option>
                  {empresas.map((item) => (
                    <option key={item.idEmpresa} value={item.idEmpresa}>
                      {item.nome}
                    </option>
                  ))}
                </select>
              </>
            ) : (
              <>
                <label className="input-label">Cliente *</label>
                <Select
                  options={clientes.map((item) => ({
                    value: item.idCliente,
                    label: `${item.nome} — ${item.cpf_Cnpj || ""}`,
                    cliente: item,
                  }))}
                  value={
                    cliente
                      ? {
                          value: cliente.idCliente,
                          label: `${cliente.nome} — ${cliente.cpf_Cnpj || ""}`,
                        }
                      : null
                  }
                  onChange={(option) => {
                    setCliente(option?.cliente || null);
                    setCarrinho([]);
                    setProdutos([]);
                    requestAnimationFrame(() => codigoRef.current?.focus());
                  }}
                  placeholder="Pesquise e selecione o cliente"
                  isClearable
                />
              </>
            )}
          </div>
          <div>
            <label className="input-label">Código de barras</label>
            <div className="relative">
              <Barcode className="absolute left-3 top-1/2 h-5 w-5 -translate-y-1/2 text-gray-400" />
              <input
                ref={codigoRef}
                autoFocus
                className="input pl-10"
                value={codigoBarras}
                onChange={(event) => setCodigoBarras(event.target.value)}
                onKeyDown={lerCodigoBarras}
                placeholder="Foque aqui e passe o leitor (Enter)"
                disabled={!idEmpresaAtiva}
              />
            </div>
            <p className="mt-1 text-xs text-gray-500">
              O leitor USB funciona como teclado e normalmente envia Enter ao final.
            </p>
          </div>
        </CardBody>
      </Card>

      <div className="grid grid-cols-1 gap-6 xl:grid-cols-2">
        <Card>
          <CardHeader>
            <div className="flex w-full items-center justify-between gap-3">
              <h2 className="text-lg font-semibold text-primary-800">Catálogo</h2>
              <input
                className="input max-w-xs"
                value={buscaProduto}
                onChange={(event) => setBuscaProduto(event.target.value)}
                placeholder="Buscar nome ou código"
                disabled={!idEmpresaAtiva}
              />
            </div>
          </CardHeader>
          <CardBody className="max-h-[28rem] space-y-2 overflow-y-auto">
            {!idEmpresaAtiva ? (
              <p className="text-sm text-gray-500">Selecione um cliente ou uma empresa para ver os produtos.</p>
            ) : produtosFiltrados.length === 0 ? (
              <p className="text-sm text-gray-500">Nenhum produto encontrado.</p>
            ) : (
              produtosFiltrados.map((produto) => (
                <button
                  type="button"
                  key={produto.idProduto}
                  onClick={() => adicionarProduto(produto)}
                  disabled={produto.estoque === 0}
                  className="flex w-full items-center justify-between rounded-lg border border-gray-200 p-3 text-left hover:border-primary-800 disabled:cursor-not-allowed disabled:opacity-50"
                >
                  <span>
                    <span className="block font-medium">{produto.nome}</span>
                    <span className="text-xs text-gray-500">
                      {produto.codigoBarras} · Estoque: {produto.estoque}
                    </span>
                  </span>
                  <span className="font-semibold">{formatCurrency(produto.preco)}</span>
                </button>
              ))
            )}
          </CardBody>
        </Card>

        <Card>
          <CardHeader>
            <h2 className="text-lg font-semibold text-primary-800">Carrinho</h2>
          </CardHeader>
          <CardBody>
            {carrinho.length === 0 ? (
              <p className="py-8 text-center text-sm text-gray-500">Leia ou selecione um produto para começar.</p>
            ) : (
              <div className="space-y-3">
                {carrinho.map((item) => (
                  <div key={item.idProduto} className="flex items-center justify-between gap-3 border-b pb-3">
                    <div className="min-w-0">
                      <p className="truncate font-medium">{item.nome}</p>
                      <p className="text-sm text-gray-500">{formatCurrency(item.preco)} cada</p>
                    </div>
                    <div className="flex items-center gap-2">
                      <button type="button" aria-label="Diminuir quantidade" onClick={() => alterarQuantidade(item.idProduto, -1)} className="rounded border p-1">
                        <Minus size={16} />
                      </button>
                      <span className="w-6 text-center">{item.quantidade}</span>
                      <button type="button" aria-label="Aumentar quantidade" onClick={() => alterarQuantidade(item.idProduto, 1)} className="rounded border p-1">
                        <Plus size={16} />
                      </button>
                      <button type="button" aria-label="Remover produto" onClick={() => setCarrinho((atual) => atual.filter((x) => x.idProduto !== item.idProduto))} className="rounded border p-1 text-red-600">
                        <Trash2 size={16} />
                      </button>
                    </div>
                    <span className="w-24 text-right font-semibold">
                      {formatCurrency(item.preco * item.quantidade)}
                    </span>
                  </div>
                ))}
                <div className="flex justify-between pt-2 text-xl font-bold">
                  <span>Total</span>
                  <span>{formatCurrency(total)}</span>
                </div>
              </div>
            )}
          </CardBody>
        </Card>
      </div>

      <Card>
        <CardHeader>
          <h2 className="text-lg font-semibold text-primary-800">Finalização</h2>
        </CardHeader>
        <CardBody className="space-y-4">
          <div className="flex flex-wrap gap-4">
            <label className="flex items-center gap-2">
              <input type="radio" name="modoPagamento" value="conta" checked={modoPagamento === "conta"} disabled={semCadastro} onChange={() => setModoPagamento("conta")} />
              Adicionar à conta do cliente
            </label>
            <label className="flex items-center gap-2">
              <input type="radio" name="modoPagamento" value="agora" checked={modoPagamento === "agora"} onChange={() => setModoPagamento("agora")} />
              Pagar agora
            </label>
          </div>

          {modoPagamento === "conta" ? (
            <div className="grid grid-cols-1 gap-4 md:grid-cols-2">
              <div>
                <label className="input-label">Parcelas (1 a 24)</label>
                <input className="input" type="number" min="1" max="24" value={parcelas} onChange={(event) => setParcelas(event.target.value)} />
              </div>
              <div>
                <label className="input-label">Primeiro vencimento (opcional)</label>
                <input className="input" type="date" value={dataPrimeiroVencimento} onChange={(event) => setDataPrimeiroVencimento(event.target.value)} />
              </div>
            </div>
          ) : (
            <div className="max-w-sm">
              <label className="input-label">Forma de pagamento</label>
              <select className="input" value={metodoPagamento} onChange={(event) => setMetodoPagamento(event.target.value)}>
                <option value="dinheiro">Dinheiro</option>
                <option value="pix">PIX</option>
                <option value="cartao_credito">Cartão de crédito</option>
                <option value="cartao_debito">Cartão de débito</option>
                <option value="transferencia">Transferência</option>
              </select>
            </div>
          )}

          <div className="flex justify-end border-t pt-4">
            <Button
              onClick={finalizarVenda}
              isLoading={salvando}
              disabled={(!cliente && !semCadastro) || !idEmpresaAtiva || carrinho.length === 0 || total <= 0}
              icon={CreditCard}
            >
              {modoPagamento === "agora" ? "Registrar venda e pagamento" : "Adicionar venda à conta"}
            </Button>
          </div>
        </CardBody>
      </Card>
    </div>
  );
};

export default Pdv;
