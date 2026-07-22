using Npgsql;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Sistema_de_Estoque_de_Produtos
{
    public partial class MainForm : Form
    {

        private Estoque estoque = new Estoque();


        public MainForm()
        {
          
            InitializeComponent();
            ConfigurarListView();
            tbxCodigo.ReadOnly = true;
        }

        // CONEXÃO
        public NpgsqlConnection Connection ()
        {
            Config configuracao  = new Config();

            return new NpgsqlConnection(configuracao.ConnString());
        }

        // EVENTOS DOS CONTROLES
        private void tbxBuscar_TextChanged(object sender, EventArgs e)
        {   //atualiza a lista conforme o texto digitado
            AtualizarLista();
        }

        private void btnNovo_Click(object sender, EventArgs e)
        {
            //prepara o formulario para um novo cadastro
            lvwEstoque.SelectedItems.Clear(); //desmarca qualquer item selecionado
            tbxCodigo.ReadOnly = true; //permite a edição do código
            tbxCodigo.Focus(); //foca o campo código

            LimparFormulario(); //limpa os campos do formulário
        }
        private void btnEditar_Click(object sender, EventArgs e)
        {   //edita o produto selecionado
            EditarSelecionado();
        }
        private void btnRemover_Click(object sender, EventArgs e)
        {
            try
            {
                var p = ProdutoSelecionado();
                if (p == null)
                {
                    MessageBox.Show("Selecione um produto para remover.", "Aviso");
                    return;
                }

                if (MessageBox.Show($"Deseja remover '{p.Descricao}'?", "Confirmação",
                    MessageBoxButtons.YesNo) == DialogResult.Yes)
                {
                    using (var conn = Connection())
                    {
                        conn.Open();

                        string sql = "DELETE FROM TGFPRO WHERE CODPROD = @cod";

                        using (var cmd = new NpgsqlCommand(sql, conn))
                        {
                            cmd.Parameters.AddWithValue("@cod", int.Parse(p.Codigo));
                            cmd.ExecuteNonQuery();
                        }
                    }

                    MessageBox.Show("Removido com sucesso!");
                    CarregarRegistros();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro ao remover: {ex.Message}");
            }
        }
        private void btnSalvar_Click(object sender, EventArgs e)
        {   //salva o produto do formulário
            try
            {
                var p = LerFormulario();

                //verifica se está editando ou adicionando um novo produto
                //ADICIONAR
                if (lvwEstoque.SelectedItems.Count == 0)
                {
                    p.Codigo = "0";
                    if (p.Codigo!= null & VerificarRegistro(p.Codigo))
                        throw new InvalidOperationException("Já existe um produto com o mesmo código.");

                    using (var conn = Connection())
                    {
                        conn.Open();
                        string sqlProd = @"
                            INSERT INTO TGFPRO (DESCPROD, FORNECEDOR, PRECO) VALUES (@desc, @forn, @preco) RETURNING CODPROD";

                        int novoCod;

                        using (var cmd = new NpgsqlCommand(sqlProd, conn))
                        {
                            cmd.Parameters.AddWithValue("@desc", p.Descricao);
                            cmd.Parameters.AddWithValue("@forn", p.Fornecedor);
                            cmd.Parameters.AddWithValue("@preco", p.Preco);

                            novoCod = (int)cmd.ExecuteScalar();
                        }

                        string sqlEst = @"INSERT INTO TGFEST (CODPROD, QUANTIDADE) VALUES (@cod, @qtd)";

                        using (var cmd = new NpgsqlCommand(sqlEst, conn))
                        {
                            cmd.Parameters.AddWithValue("@cod", novoCod);
                            cmd.Parameters.AddWithValue("@qtd", p.Quantidade);
                            cmd.ExecuteNonQuery();
                        }
                    }
                }
                //EDICAO
                else
                {
                    using (var conn = Connection())
                    {
                        conn.Open();
                        string sql = @"
                            UPDATE TGFPRO
                               SET DESCPROD = @d,
                                   FORNECEDOR = @f,
                                   PRECO = @p
                             WHERE CODPROD = @c";

                        using (var cmd = new NpgsqlCommand(sql, conn))
                        {
                            cmd.Parameters.AddWithValue("@d", p.Descricao);
                            cmd.Parameters.AddWithValue("@f", p.Fornecedor);
                            cmd.Parameters.AddWithValue("@p", p.Preco);
                            cmd.Parameters.AddWithValue("@c", int.Parse(p.Codigo));

                            cmd.ExecuteNonQuery();
                        }

                        string sqlQtd = "UPDATE TGFEST SET QUANTIDADE = @q WHERE CODPROD = @c";

                        using (var cmd = new NpgsqlCommand(sqlQtd, conn))
                        {
                            cmd.Parameters.AddWithValue("@q", p.Quantidade);
                            cmd.Parameters.AddWithValue("@c", int.Parse(p.Codigo));
                            cmd.ExecuteNonQuery();
                        }
                    }
                }

                AtualizarLista();
                lvwEstoque.SelectedItems.Clear(); //desmarca qualquer item selecionado
                tbxCodigo.ReadOnly = true; //permite a edição do código
                LimparFormulario(); //limpa os campos do formulário

                MessageBox.Show("Produto salvo com sucesso.", "Sucesso", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            // tratamento de exceções específicas
            catch (FormatException ex)
            {
                MessageBox.Show($"Erro de formato: {ex.Message}", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (ArgumentException ex)
            {
                MessageBox.Show($"Erro de argumento: {ex.Message}", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show($"Operação inválida: {ex.Message}", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ocorreu um erro ao salvar o produto: {ex.Message}", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        

        // MÉTODOS AUXILIARES
        private void ConfigurarListView()
        {
            // Método para configurar o ListView lvwEstoque
            // Configurações iniciais do ListView
            lvwEstoque.View = View.Details;
            lvwEstoque.FullRowSelect = true;
            lvwEstoque.GridLines = true;
            lvwEstoque.MultiSelect = false;
            lvwEstoque.HideSelection = false;

            // Adiciona colunas ao ListView se ainda não existirem
            if (lvwEstoque.Columns.Count == 0)
            {
                lvwEstoque.Columns.Add("Código", 100, HorizontalAlignment.Left);
                lvwEstoque.Columns.Add("Descrição", 220, HorizontalAlignment.Left);
                lvwEstoque.Columns.Add("Fornecedor", 160, HorizontalAlignment.Left);
                lvwEstoque.Columns.Add("Preço", 80, HorizontalAlignment.Right);
                lvwEstoque.Columns.Add("Quantidade", 90, HorizontalAlignment.Right);
            }
        }
        private void AtualizarLista()
        {
            // configura o ListView
            //busca conforme o texto digitado
            string busca = tbxBuscar.Text.Trim();

            try
            {
                DataTable dt = new DataTable();

                string sql = @"
                    SELECT p.codprod, p.descprod, p.fornecedor, p.preco, e.quantidade
                    FROM tgfpro p
                    JOIN tgfesT e ON e.codprod = p.codprod
                    WHERE UPPER(p.descprod) LIKE UPPER(@busca)
                    ORDER BY p.codprod";

                using (var conn = Connection())
                using (var da = new NpgsqlDataAdapter(sql, conn))
                {
                    da.SelectCommand.Parameters.AddWithValue("@busca", "%" + busca + "%");
                    da.Fill(dt);
                }

                PreencherListView(dt);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro ao buscar: {ex.Message}");
            }

        }
        private Produto ProdutoSelecionado()
        {
            // método para recuperar o produto selecionado no ListView
            //verficia se há um item selecionado
            if (lvwEstoque.SelectedItems.Count == 0)
                return null;
            //seleciona o primeiro item
            var item = lvwEstoque.SelectedItems[0];
            //recupera o codigo do produto da primeira coluna
            string codigo = item.SubItems[0].Text.Trim();

            string sql = @"
            SELECT p.codprod, p.descprod, p.fornecedor, p.preco, e.quantidade
            FROM tgfpro p
            JOIN tgfesT e ON e.codprod = p.codprod
            WHERE p.codprod = @cod";

            using (var conn = Connection())
            using (var cmd = new NpgsqlCommand(sql, conn))
            {
                conn.Open();
                cmd.Parameters.AddWithValue("@cod", int.Parse(codigo));

                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        return new Produto(
                            reader["codprod"].ToString(),
                            reader["descprod"].ToString(),
                            reader["fornecedor"].ToString(),
                            float.Parse(reader["preco"].ToString(), CultureInfo.InvariantCulture),
                            int.Parse(reader["quantidade"].ToString())
                        );
                    }
                }
            }

            return null;
        }
        private void EditarSelecionado()
        {
            //edita o produto selecionado no ListView

            var p = ProdutoSelecionado();
            // verifica se há um produto selecionado
            if (p == null)
            {
                MessageBox.Show("Selecione um produto para editar.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            //preenche o formulário com os dados do produto selecionado
            tbxCodigo.Text = p.Codigo;
            tbxDescricao.Text = p.Descricao;
            tbxFornecedor.Text = p.Fornecedor;
            tbxPreco.Text = p.Preco.ToString("0.##", new CultureInfo("pt-BR"));
            tbxQuantidade.Text = p.Quantidade.ToString();

            tbxCodigo.ReadOnly = true; //impede a edição do código
            tbxCodigo.Focus(); //foca o campo código
            tbxCodigo.SelectAll(); //seleciona todo o texto do código
        }
        private Produto LerFormulario()
        {
            // le os dados do formulário 
            tbxCodigo.ReadOnly = true;
            string codigo = tbxCodigo.Text.Trim();
            string descricao = tbxDescricao.Text.Trim();
            string fornecedor = tbxFornecedor.Text.Trim();
            //valida os dados
            if (string.IsNullOrEmpty(descricao))
                throw new ArgumentException("A descrição não pode estar vazia.");
            // analisar o preço removendo o "R$" e convertendo para float
            string textoPreco = tbxPreco.Text.Replace("R$", " ").Trim();
            if (!float.TryParse(textoPreco, NumberStyles.Float, new CultureInfo("pt-BR"), out float preco))
                throw new ArgumentException("Preço inválido. Use vírgula como separador.");

            if (!int.TryParse(tbxQuantidade.Text.Trim(), out int quantidade))
                throw new ArgumentException("Quantidade inválida. Deve ser um número inteiro.");
            // cria e retorna o objeto Produto
            return new Produto(codigo, descricao, fornecedor, preco, quantidade);
        }
        private void LimparFormulario()
        {
            // limpa os campos do formulário
            tbxCodigo.Clear();
            tbxDescricao.Clear();
            tbxFornecedor.Clear();
            tbxPreco.Clear();
            tbxQuantidade.Clear();

            // foca o campo código
            tbxCodigo.Focus();
            tbxCodigo.ReadOnly = true;
        }


        public void CarregarRegistros()
        {
            try
            {
                DataTable dt = new DataTable();
                string sql = @"
                    SELECT p.codprod, p.descprod, p.fornecedor, p.preco, e.quantidade
                    FROM tgfpro p
                    JOIN tgfesT e ON e.codprod = p.codprod
                    ORDER BY p.codprod";

                using (var conn = Connection())
                using (var da = new NpgsqlDataAdapter(sql, conn))
                {
                    da.Fill(dt);
                }

                PreencherListView(dt);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro ao carregar registros: {ex.Message}");
            }
        }

        public bool VerificarRegistro(string codProd)
        {
            DataTable dt = new DataTable();
            string sql = "SELECT CODPROD FROM TGFPRO WHERE CODPROD = @cod";

            using (var conn = Connection())
            using (var da = new NpgsqlDataAdapter(sql, conn))
            {
                da.SelectCommand.Parameters.AddWithValue("@cod", int.Parse(codProd));
                da.Fill(dt);
            }

            return dt.Rows.Count > 0;
        }

        // EVENTOS DO FORM
        private void MainForm_Load(object sender, EventArgs e)
        {   // evento disparado ao carregar o formulário
            CarregarRegistros();
        }

        //  PREENCHER O LISTVIEW
        private void PreencherListView(DataTable dt)
        {
            // atualiza o ListView com os dados filtrados
            lvwEstoque.BeginUpdate();
            lvwEstoque.Items.Clear();

            foreach (DataRow row in dt.Rows)
            {
                ListViewItem item = new ListViewItem(row["codprod"].ToString());
                item.SubItems.Add(row["descprod"].ToString());
                item.SubItems.Add(row["fornecedor"].ToString());
                item.SubItems.Add(row["preco"].ToString());
                item.SubItems.Add(row["quantidade"].ToString());

                lvwEstoque.Items.Add(item);
            }

            lvwEstoque.EndUpdate(); //finaliza a atualização do ListView

            for (int i = 0; i < lvwEstoque.Columns.Count; i++)
            {
                lvwEstoque.Columns[i].Width = -2; //ajusta a largura das colunas ao conteúdo
            }
        }

        private void tbxPreco_Leave(object sender, EventArgs e)
        {
            // evento para formatar o preço ao sair do campo, sempre formata pra R$ XX,XX
            // mascar o campo para aceitar apenas números e vírgula
            if (float.TryParse(tbxPreco.Text, NumberStyles.Any, new CultureInfo("pt-Br"), out float preco))
            {
                tbxPreco.Text = preco.ToString("C2", new CultureInfo("pt-BR"));
            }
        }
        private void tbxPreco_Enter(object sender, EventArgs e)
        {
            // remove a formatação ao entrar no campo
            tbxPreco.Text = tbxPreco.Text.Replace("R$", "").Trim();
        }
    }

}
