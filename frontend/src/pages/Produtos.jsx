import React, { useEffect, useRef, useState } from "react";
import api from "../services/api";
import toast from "react-hot-toast";
import { PencilSquareIcon, PlusIcon } from "@heroicons/react/24/outline";
import { Barcode } from "lucide-react";
import Button from "../components/ui/Button";
import Card, { CardBody, CardHeader } from "../components/ui/Card";

const emptyForm = {
  codigoBarras: "",
  nome: "",
  preco: "",
  estoque: "",
  idEmpresa: "",
};

const Produtos = () => {
  const [empresas, setEmpresas] = useState([]);
  const [produtos, setProdutos] = useState([]);
  const [form, setForm] = useState(emptyForm);
  const [produtoEditando, setProdutoEditando] = useState(null);
  const [loading, setLoading] = useState(false);
  const codigoBarrasRef = useRef(null);

  useEffect(() => {
    api.get("/empresa")
      .then((response) => setEmpresas(response.data))
      .catch(() => toast.error("Erro ao carregar empresas"));
  }, []);

  const carregarProdutos = async (idEmpresa) => {
    if (!idEmpresa) {
      setProdutos([]);
      return;
    }

    try {
      const response = await api.get("/produtos", { params: { idEmpresa } });
      setProdutos(response.data);
    } catch {
      toast.error("Erro ao carregar produtos");
    }
  };

  const handleEmpresaChange = (event) => {
    const idEmpresa = event.target.value;
    setForm({ ...emptyForm, idEmpresa });
    setProdutoEditando(null);
    carregarProdutos(idEmpresa);
  };

  const handleSubmit = async (event) => {
    event.preventDefault();
    if (!form.idEmpresa || !form.codigoBarras.trim() || !form.nome.trim()) {
      toast.error("Preencha a empresa, o código de barras e o nome");
      return;
    }

    setLoading(true);
    const payload = {
      codigoBarras: form.codigoBarras.trim(),
      nome: form.nome.trim(),
      preco: Number(form.preco),
      estoque: Number(form.estoque),
      idEmpresa: Number(form.idEmpresa),
      ...(produtoEditando ? { ativo: produtoEditando.ativo } : {}),
    };

    try {
      if (produtoEditando) {
        await api.put(`/produtos/${produtoEditando.idProduto}`, payload);
        toast.success("Produto atualizado");
      } else {
        await api.post("/produtos", payload);
        toast.success("Produto cadastrado");
      }
      await carregarProdutos(form.idEmpresa);
      setForm({ ...emptyForm, idEmpresa: form.idEmpresa });
      setProdutoEditando(null);
    } catch (error) {
      toast.error(error.response?.data?.erro || "Erro ao salvar produto");
    } finally {
      setLoading(false);
    }
  };

  const editarProduto = (produto) => {
    setProdutoEditando(produto);
    setForm({
      codigoBarras: produto.codigoBarras,
      nome: produto.nome,
      preco: String(produto.preco),
      estoque: String(produto.estoque),
      idEmpresa: String(produto.idEmpresa),
    });
  };

  const confirmarLeituraCodigo = (event) => {
    if (event.key === "Enter") {
      event.preventDefault();
      if (form.codigoBarras.trim()) {
        toast.success("Código de barras lido");
      }
    }
  };

  const formatCurrency = (value) =>
    new Intl.NumberFormat("pt-BR", {
      style: "currency",
      currency: "BRL",
    }).format(value || 0);

  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-2xl font-bold text-gray-900">Produtos</h1>
        <p className="mt-1 text-sm text-gray-500">
          Cadastre produtos, códigos de barras, preços e estoque.
        </p>
      </div>

      <Card>
        <CardHeader>
          <h2 className="text-lg font-semibold text-primary-800">
            {produtoEditando ? "Editar produto" : "Cadastrar produto"}
          </h2>
        </CardHeader>
        <CardBody>
          <form onSubmit={handleSubmit} className="grid grid-cols-1 gap-4 md:grid-cols-2">
            <div>
              <label className="input-label">Empresa *</label>
              <select
                className="input"
                value={form.idEmpresa}
                onChange={handleEmpresaChange}
                required
              >
                <option value="">Selecione uma empresa</option>
                {empresas.map((empresa) => (
                  <option key={empresa.idEmpresa} value={empresa.idEmpresa}>
                    {empresa.nome}
                  </option>
                ))}
              </select>
            </div>
            <div>
              <label className="input-label">Código de barras *</label>
              <div className="flex gap-2">
                <input
                  ref={codigoBarrasRef}
                  className="input min-w-0 flex-1"
                  value={form.codigoBarras}
                  onChange={(event) =>
                    setForm({ ...form, codigoBarras: event.target.value })
                  }
                  onKeyDown={confirmarLeituraCodigo}
                  maxLength={80}
                  required
                />
                <Button
                  type="button"
                  variant="outline"
                  size="sm"
                  icon={Barcode}
                  onClick={() => {
                    codigoBarrasRef.current?.focus();
                    codigoBarrasRef.current?.select();
                  }}
                >
                  Ler com leitor
                </Button>
              </div>
              <p className="mt-1 text-xs text-gray-500">
                Clique no botão e passe o leitor USB; o código será preenchido automaticamente.
              </p>
            </div>
            <div>
              <label className="input-label">Nome do produto *</label>
              <input
                className="input"
                value={form.nome}
                onChange={(event) => setForm({ ...form, nome: event.target.value })}
                maxLength={160}
                required
              />
            </div>
            <div>
              <label className="input-label">Preço de venda *</label>
              <input
                className="input"
                type="number"
                min="0.01"
                step="0.01"
                value={form.preco}
                onChange={(event) => setForm({ ...form, preco: event.target.value })}
                required
              />
            </div>
            <div>
              <label className="input-label">Estoque inicial/atual *</label>
              <input
                className="input"
                type="number"
                min="0"
                step="1"
                value={form.estoque}
                onChange={(event) => setForm({ ...form, estoque: event.target.value })}
                required
              />
            </div>
            <div className="flex items-end gap-2">
              <Button type="submit" isLoading={loading} icon={produtoEditando ? PencilSquareIcon : PlusIcon}>
                {produtoEditando ? "Salvar alterações" : "Cadastrar produto"}
              </Button>
              {produtoEditando && (
                <Button
                  type="button"
                  variant="outline"
                  onClick={() => {
                    setProdutoEditando(null);
                    setForm({ ...emptyForm, idEmpresa: form.idEmpresa });
                  }}
                >
                  Cancelar
                </Button>
              )}
            </div>
          </form>
        </CardBody>
      </Card>

      <Card>
        <CardHeader>
          <h2 className="text-lg font-semibold text-primary-800">Catálogo</h2>
        </CardHeader>
        <CardBody className="p-0">
          <div className="overflow-x-auto">
            <table className="min-w-full">
              <thead className="bg-gray-50">
                <tr>
                  {["Código de barras", "Produto", "Preço", "Estoque", "Ação"].map((heading) => (
                    <th key={heading} className="px-6 py-3 text-left text-xs font-semibold uppercase text-gray-600">
                      {heading}
                    </th>
                  ))}
                </tr>
              </thead>
              <tbody className="divide-y divide-gray-100">
                {produtos.map((produto) => (
                  <tr key={produto.idProduto}>
                    <td className="px-6 py-4 text-sm">{produto.codigoBarras}</td>
                    <td className="px-6 py-4 text-sm font-medium">{produto.nome}</td>
                    <td className="px-6 py-4 text-sm">{formatCurrency(produto.preco)}</td>
                    <td className="px-6 py-4 text-sm">{produto.estoque}</td>
                    <td className="px-6 py-4">
                      <Button variant="outline" size="sm" onClick={() => editarProduto(produto)}>
                        Editar
                      </Button>
                    </td>
                  </tr>
                ))}
                {form.idEmpresa && produtos.length === 0 && (
                  <tr>
                    <td colSpan="5" className="px-6 py-8 text-center text-sm text-gray-500">
                      Nenhum produto cadastrado para esta empresa.
                    </td>
                  </tr>
                )}
              </tbody>
            </table>
          </div>
        </CardBody>
      </Card>
    </div>
  );
};

export default Produtos;
