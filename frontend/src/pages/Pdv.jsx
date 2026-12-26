import React, { useEffect, useMemo, useRef, useState } from "react";
import api from "../services/api";
import toast from "react-hot-toast";
import {
  Barcode,
  ChevronDown,
  CreditCard,
  Minus,
  Plus,
  Trash2,
} from "lucide-react";
import Button from "../components/ui/Button";
import Card, { CardBody, CardHeader } from "../components/ui/Card";
import Modal from "../components/ui/Modal";
import { CupomModal } from "../components/Cupom";

const Pdv = () => {
  const [clientes, setClientes] = useState([]);
  const [empresas, setEmpresas] = useState([]);
  const [cliente, setCliente] = useState(null);
  const [nomeNoCupom, setNomeNoCupom] = useState("");
  const [cupom, setCupom] = useState(null);
  const [clienteModalOpen, setClienteModalOpen] = useState(false);
  const [buscaCliente, setBuscaCliente] = useState("");
  const [semCadastro, setSemCadastro] = useState(false);
  const [empresaSemCadastro, setEmpresaSemCadastro] = useState("");
  const [produtos, setProdutos] = useState([]);
  const [carrinho, setCarrinho] = useState([]);
  const [codigoBarras, setCodigoBarras] = useState("");
  const [modoPagamento, setModoPagamento] = useState("conta");
  const [metodoPagamento, setMetodoPagamento] = useState("dinheiro");
  const [valorRecebido, setValorRecebido] = useState("");
  const [parcelas, setParcelas] = useState("1");
  const [dataPrimeiroVencimento, setDataPrimeiroVencimento] = useState("");
  const [buscaProduto, setBuscaProduto] = useState("");
  const [salvando, setSalvando] = useState(false);
  const [salvandoCupom, setSalvandoCupom] = useState(false);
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
  const troco =
    metodoPagamento === "dinheiro" && valorRecebido
      ? Math.max(0, Number(valorRecebido) - total)
      : 0;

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

  const definirQuantidade = (idProduto, quantidadeInformada) => {
    const quantidade = Number(quantidadeInformada);
    setCarrinho((atual) =>
      atual.map((item) => {
        if (item.idProduto !== idProduto) return item;
        if (!Number.isInteger(quantidade) || quantidade < 1) return item;
        if (quantidade > item.estoque) {
          toast.error(`Estoque disponível: ${item.estoque}`);
          return item;
        }
        return { ...item, quantidade };
      })
    );
  };

  const alterarTipoVenda = (vendaSemCadastro) => {
    setSemCadastro(vendaSemCadastro);
    setCliente(null);
    setNomeNoCupom("");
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
    if (
      modoPagamento === "agora" &&
      metodoPagamento === "dinheiro" &&
      (!valorRecebido || Number(valorRecebido) < total)
    ) {
      toast.error("Informe o valor recebido, igual ou maior que o total da venda");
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
        nomeNoCupom: nomeNoCupom.trim(),
        pagarAgora: modoPagamento === "agora",
        metodoPagamento: modoPagamento === "agora" ? metodoPagamento : "",
        parcelas: Number(parcelas),
        dataPrimeiroVencimento: dataPrimeiroVencimento || null,
      });

      toast.success(
        `Venda #${response.data.idCompra} registrada: ${formatCurrency(response.data.valorTotal)}`
      );
      setCarrinho([]);
      try {
        if (!response.data.cupomToken) {
          throw new Error("A venda foi registrada sem o token do cupom.");
        }
        const cupomResponse = await api.get(
          `/compras/cupom/${encodeURIComponent(response.data.cupomToken)}`
        );
        setCupom(cupomResponse.data);
      } catch (cupomError) {
        console.error("Erro ao carregar cupom da venda:", cupomError);
        toast.error("Venda registrada, mas não foi possível carregar o cupom.");
      }
      const atualizado = await api.get("/produtos", {
        params: { idEmpresa: empresaVendaId },
      });
      setProdutos(atualizado.data);
      setNomeNoCupom("");
      setValorRecebido("");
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

  const prepararEdicaoCupom = async () => {
    if (!cupom || cupom.cancelada) return false;
    try {
      const response = await api.get("/produtos", {
        params: { idEmpresa: cupom.idEmpresa },
      });
      setProdutos(response.data);
      return true;
    } catch (error) {
      console.error("Erro ao carregar produtos para editar a venda:", error);
      toast.error("Não foi possível carregar os produtos para edição");
      return false;
    }
  };

  const salvarEdicaoCupom = async (dados) => {
    if (!cupom) return;
    setSalvandoCupom(true);
    try {
      await api.put(`/pdv/vendas/${cupom.idCompra}`, dados);
      const itensAtualizados = dados.itens.map((item) => {
        const produto = produtos.find(
          (disponivel) => disponivel.idProduto === item.idProduto
        );
        const itemAnterior = cupom.itens.find(
          (anterior) => anterior.idProduto === item.idProduto
        );
        return {
          idProduto: item.idProduto,
          descricao: produto?.nome || itemAnterior?.descricao || "",
          quantidade: item.quantidade,
          valorUnitario: item.precoUnitario,
          total: item.quantidade * item.precoUnitario,
        };
      });
      const valorTotal = itensAtualizados.reduce(
        (totalAtual, item) => totalAtual + item.total,
        0
      );
      setCupom({
        ...cupom,
        nomeNoCupom: dados.nomeNoCupom?.trim() || cupom.cliente,
        valorTotal,
        entrada: cupom.pagaNaCompra ? valorTotal : 0,
        restante: cupom.pagaNaCompra ? 0 : valorTotal,
        itens: itensAtualizados,
      });
      toast.success("Venda atualizada com sucesso");
      try {
        const response = await api.get(
          `/compras/cupom/${encodeURIComponent(cupom.cupomToken)}`
        );
        setCupom(response.data);
      } catch (error) {
        console.error("Erro ao atualizar os dados do cupom:", error);
        toast.error("Venda atualizada, mas não foi possível recarregar o cupom");
      }
      try {
        const produtosAtualizados = await api.get("/produtos", {
          params: { idEmpresa: cupom.idEmpresa },
        });
        setProdutos(produtosAtualizados.data);
      } catch (error) {
        console.error("Erro ao atualizar o estoque do catálogo:", error);
        toast.error("Venda atualizada, mas não foi possível atualizar o catálogo");
      }
    } catch (error) {
      toast.error(error.response?.data?.erro || "Erro ao atualizar a venda");
      throw error;
    } finally {
      setSalvandoCupom(false);
    }
  };

  const cancelarVendaCupom = async () => {
    if (!cupom) return;
    setSalvandoCupom(true);
    try {
      await api.post(`/pdv/vendas/${cupom.idCompra}/cancelamento`);
      setCupom({ ...cupom, cancelada: true });
      toast.success("Venda cancelada e estoque reposto");
      try {
        const response = await api.get(
          `/compras/cupom/${encodeURIComponent(cupom.cupomToken)}`
        );
        setCupom(response.data);
      } catch (error) {
        console.error("Erro ao atualizar o cupom cancelado:", error);
        toast.error("Venda cancelada, mas não foi possível recarregar o cupom");
      }
      try {
        const atualizado = await api.get("/produtos", {
          params: { idEmpresa: cupom.idEmpresa },
        });
        setProdutos(atualizado.data);
      } catch (error) {
        console.error("Erro ao atualizar o estoque do catálogo:", error);
        toast.error("Venda cancelada, mas não foi possível atualizar o catálogo");
      }
    } catch (error) {
      toast.error(error.response?.data?.erro || "Erro ao cancelar a venda");
    } finally {
      setSalvandoCupom(false);
    }
  };

  const produtosFiltrados = produtos.filter((produto) =>
    `${produto.nome} ${produto.codigoBarras}`
      .toLowerCase()
      .includes(buscaProduto.toLowerCase())
  );
  const clientesFiltrados = clientes.filter((item) =>
    `${item.nome || ""} ${item.cpf_Cnpj || ""}`
      .toLowerCase()
      .includes(buscaCliente.toLowerCase())
  );

  const selecionarCliente = (item) => {
    setCliente(item);
    setNomeNoCupom(item?.nome || "");
    setClienteModalOpen(false);
    setCarrinho([]);
    setProdutos([]);
    requestAnimationFrame(() => codigoRef.current?.focus());
  };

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
                <button
                  type="button"
                  onClick={() => {
                    setBuscaCliente("");
                    setClienteModalOpen(true);
                  }}
                  aria-haspopup="dialog"
                  className="flex min-h-12 w-full items-center justify-between gap-3 rounded-lg border border-gray-200 bg-white px-3.5 py-2.5 text-left transition-colors hover:border-primary-800 focus:outline-none focus:ring-2 focus:ring-primary-800/20"
                >
                  {cliente ? (
                    <span className="min-w-0">
                      <span className="block break-words text-sm font-medium text-gray-900">
                        {cliente.nome}
                      </span>
                      <span className="block text-xs text-gray-500">
                        {cliente.cpf_Cnpj || "Documento não informado"}
                      </span>
                    </span>
                  ) : (
                    <span className="text-sm text-gray-500">
                      Pesquise e selecione o cliente
                    </span>
                  )}
                  <ChevronDown className="h-5 w-5 flex-shrink-0 text-gray-400" />
                </button>
              </>
            )}
            <div className="mt-3">
              <label className="input-label">Nome no cupom (opcional)</label>
              <input
                className="input"
                value={nomeNoCupom}
                onChange={(event) => setNomeNoCupom(event.target.value)}
                maxLength={120}
                placeholder="Nome que aparecerá no cupom"
              />
            </div>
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
                      <input
                        type="number"
                        min="1"
                        max={item.estoque}
                        aria-label={`Quantidade de ${item.nome}`}
                        value={item.quantidade}
                        onChange={(event) =>
                          definirQuantidade(item.idProduto, event.target.value)
                        }
                        className="w-16 rounded border px-2 py-1 text-center"
                      />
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
            <div className="grid max-w-xl grid-cols-1 gap-4 sm:grid-cols-2">
              <div>
                <label className="input-label">Forma de pagamento</label>
                <select className="input" value={metodoPagamento} onChange={(event) => setMetodoPagamento(event.target.value)}>
                  <option value="dinheiro">Dinheiro</option>
                  <option value="pix">PIX</option>
                  <option value="cartao_credito">Cartão de crédito</option>
                  <option value="cartao_debito">Cartão de débito</option>
                  <option value="transferencia">Transferência</option>
                </select>
              </div>
              {metodoPagamento === "dinheiro" && (
                <div>
                  <label className="input-label">Valor recebido</label>
                  <input
                    className="input"
                    type="number"
                    min={total}
                    step="0.01"
                    value={valorRecebido}
                    onChange={(event) => setValorRecebido(event.target.value)}
                    placeholder={total.toFixed(2)}
                  />
                  <p className="mt-1 text-sm font-semibold text-success">
                    {Number(valorRecebido) < total
                      ? `Falta: ${formatCurrency(total - Number(valorRecebido))}`
                      : `Troco: ${formatCurrency(troco)}`}
                  </p>
                </div>
              )}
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

      <Modal
        isOpen={clienteModalOpen}
        onClose={() => setClienteModalOpen(false)}
        title="Selecionar cliente"
        size="lg"
      >
        <div className="space-y-4">
          <input
            autoFocus
            className="input"
            value={buscaCliente}
            onChange={(event) => setBuscaCliente(event.target.value)}
            placeholder="Buscar por nome ou CPF/CNPJ"
          />
          <div className="max-h-[50vh] space-y-2 overflow-y-auto">
            {clientesFiltrados.length > 0 ? (
              clientesFiltrados.map((item) => (
                <button
                  type="button"
                  key={item.idCliente}
                  onClick={() => selecionarCliente(item)}
                  className={`w-full rounded-lg border p-4 text-left transition-colors hover:border-primary-800 hover:bg-primary-800/5 ${
                    cliente?.idCliente === item.idCliente
                      ? "border-primary-800 bg-primary-800/5"
                      : "border-gray-200"
                  }`}
                >
                  <span className="block break-words font-semibold text-gray-900">
                    {item.nome}
                  </span>
                  <span className="mt-1 block text-sm text-gray-500">
                    {item.cpf_Cnpj || "Documento não informado"}
                  </span>
                </button>
              ))
            ) : (
              <p className="py-8 text-center text-sm text-gray-500">
                Nenhum cliente encontrado.
              </p>
            )}
          </div>
          {cliente && (
            <button
              type="button"
              onClick={() => selecionarCliente(null)}
              className="text-sm font-medium text-danger hover:underline"
            >
              Limpar cliente selecionado
            </button>
          )}
        </div>
      </Modal>
      <CupomModal
        cupom={cupom}
        products={produtos}
        editable
        isSaving={salvandoCupom}
        onEditStart={prepararEdicaoCupom}
        onSave={salvarEdicaoCupom}
        onCancelSale={cancelarVendaCupom}
        onClose={() => setCupom(null)}
      />
    </div>
  );
};

export default Pdv;
