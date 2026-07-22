using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Sistema_de_Estoque_de_Produtos
{
    internal class Estoque
    {
        private List<Produto> itens = new List<Produto>();

        public List<Produto> Itens { get => itens; set => itens = value; }

        private void ValidarProduto(Produto p)
        {
            if (p == null)
                throw new ArgumentNullException(nameof(p), "O produto não pode ser nulo.");
            if (string.IsNullOrWhiteSpace(p.Descricao))
                throw new ArgumentException("A descrição não pode estar vazia.");
            if (p.Preco < 0)
                throw new ArgumentException("O preço não pode ser negativo.");
            if (p.Quantidade < 0)
                throw new ArgumentException("A quantidade não pode ser negativa.");
        }
    }
}
