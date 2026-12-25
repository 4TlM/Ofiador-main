import React, { useEffect, useState } from "react";
import { useParams } from "react-router-dom";
import toast from "react-hot-toast";
import api from "../services/api";
import { CupomDigital } from "../components/Cupom";

const CupomPublico = () => {
  const { token } = useParams();
  const [cupom, setCupom] = useState(null);
  const [loading, setLoading] = useState(true);
  const [erro, setErro] = useState(false);

  useEffect(() => {
    let cancelado = false;

    api
      .get(`/compras/cupom/${encodeURIComponent(token)}`)
      .then((response) => {
        if (!cancelado) setCupom(response.data);
      })
      .catch((error) => {
        console.error("Erro ao carregar cupom:", error);
        if (!cancelado) {
          setErro(true);
          toast.error("Não foi possível abrir este cupom.");
        }
      })
      .finally(() => {
        if (!cancelado) setLoading(false);
      });

    return () => {
      cancelado = true;
    };
  }, [token]);

  if (loading) {
    return (
      <div className="flex min-h-screen items-center justify-center text-gray-600">
        Carregando cupom...
      </div>
    );
  }

  if (erro || !cupom) {
    return (
      <div className="flex min-h-screen items-center justify-center p-6 text-center text-gray-600">
        Este cupom não foi encontrado ou o link é inválido.
      </div>
    );
  }

  return <CupomDigital cupom={cupom} />;
};

export default CupomPublico;
