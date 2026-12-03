using System.Security.Claims;
using Bibliotec_MVC___manha.Data;
using Bibliotec_MVC___manha.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Internal;

namespace Bibliotec_MVC___manha.Controllers;

[Authorize(Roles = "Administrador")]
public class UsuarioController : Controller
{
    private readonly AppDbContext _context;

    //Permite acessar as informalçoes do ambiente da aplicação, como o caminho da pasta wwroot

    private readonly IWebHostEnvironment _enviroment;

    private readonly IPasswordHasher<Usuario> _passwordHasher;

    public UsuarioController(AppDbContext context, IWebHostEnvironment enviroement, IPasswordHasher<Usuario> passwordHasher)
    {
        _context = context;
        _enviroment = enviroement;
        _passwordHasher = passwordHasher;
    }

    //Carrega os cursos cadastrados no banco de dados
    //O ViewBag utiliza tipagem dinamica, permitindo criar e acessar as propriedades sem precisa realizr conversão explicita de tipo.
    private async Task CarregarCursos()
    {
        ViewBag.Cursos = await _context.Curso
        .OrderBy(c => c.Nome)
        .ToListAsync();
    }

    [HttpGet]
    public async Task<IActionResult> Cadastrar()
    {   //Carrega os cursos cadastrados
        await CarregarCursos();

        //Retorna a view com uma view model vazia
        //Por boas práticas, é legal retornar a view model para garantir que o model seja inicializado
        return View(new CadastrarUsuarioViewModel());
    }

    [HttpPost]

    public async Task<IActionResult> Cadastrar(CadastrarUsuarioViewModel model)
    {
        if (model.TipoUsuario != "Aluno" && model.TipoUsuario != "Administrador")
        {
            ModelState.AddModelError("TipoUsuario", "Tipo de usuario Invalido.");
        }

        bool emailExiste = await _context.Usuario.AnyAsync(u => u.Email == model.Email);

        if (emailExiste)
        {
            ModelState.AddModelError("Email", "Este e-mail já está cadastrado.");
        }
        //valida campos especificos de aluno

        if (model.TipoUsuario == "Aluno")
        {
            //valida se o campo está vazio ou se possui espaço em branco
            if (string.IsNullOrWhiteSpace(model.Matricula))
            {
                ModelState.AddModelError("Matricula", "Informe a matrícula");
            }
            else
            {
                bool matriculaExiste = await _context.Aluno.AnyAsync(a => a.Matricula == model.Matricula);
                if (matriculaExiste)
                {
                    ModelState.AddModelError("Matricula", "Esta matricula já está cadastrada");
                }
            }
            if (!model.DataNascimento.HasValue)
            {
                ModelState.AddModelError("DataNAsciemento", "Informe a data de nascimento");
            }
            else if (model.DataNascimento.Value >= DateOnly.FromDateTime(DateTime.Today))
            {
                ModelState.AddModelError("DataNascimento", "Data de Nascimento inválida");
            }

            bool cursoExiste = await _context.Curso.AnyAsync(c => c.IdCurso == model.IdCurso);

            if (!cursoExiste)
            {
                ModelState.AddModelError("Inicio", "Selecione um curso válido");
            }
        }

        //valida os campos especificos do administrador 
        if (model.TipoUsuario == "Administrador")
        {
            if (string.IsNullOrWhiteSpace(model.NIF))
            {
                ModelState.AddModelError("NIF", "Informe o NIF");
            }
            else
            {
                bool nifExiste = await _context.Administrador.AnyAsync(a => a.NIF == model.NIF);

                if (nifExiste)
                {
                    ModelState.AddModelError("NIF", "Este NIF já está cadastrado");

                }

            }

        }

        //Verificar a extensão da imagem
        if (model.Foto != null)
        {
            //obtêm a estensão do arquivo e converte para letras minusculas
            var extensao = Path.GetExtension(model.Foto.FileName).ToLower();

            string[] extensoesPermitidas = { ".jpg", ".jpeg", ".png", ".webp" };
            //Verifica se a extensão do arquivo está entre as permitidas 
            //Contains (extensão) -> verifica se determinado valor está dentro do array, retorna true ou false
            if (!extensoesPermitidas.Contains(extensao))
            {
                ModelState.AddModelError("Foto", "Formato de imagem inválida");
            }
        }
        //verifica se existe erros de validação
        if (!ModelState.IsValid)
        {
            //Temos que carregar os cursos novamente, pois a viewbag não mantem os dados entre as requisições
            //Para preencher o select novamente, precisamoschamar carregarCursos();Novamente
            await CarregarCursos();
            return View(model);
        }

        //Cria um novo usuário
        Usuario usuario = new Usuario
        {
            Nome = model.Nome,
            Email = model.Email,
            DataCadastro = DateTime.Now,
            Excluido = false
        };


        //Gera o hash da senha

        usuario.Senha = _passwordHasher.HashPassword(usuario, model.Senha);


        //Verifica se uma foto foi enviada
        if (model.Foto != null)
        {
            //Define a pasta onde as fotos são armazenadas
            //_enviroment.webRootPath:Retorna o caminho fisico da pasta wwroot
            //Path.Combine():combina as partes do caminho, utilizando os separadores adequadas do sistema operacional
            //"Imgs" ,"Usuarios" -> são as subpasta onde as imagens serão armazanadas
            var pasta = Path.Combine(_enviroment.WebRootPath, "imgs", "usuarios");

            //Cria a pasta caso ela não exista
            Directory.CreateDirectory(pasta);

            //Obtém a extensão da imagem(que já validamos antes)
            var extensao = Path.GetExtension(model.Foto.FileName).ToLower();

            //Gera um nome único para a imagem
            var nomeArquivo = Guid.NewGuid().ToString() + extensao;


            //Monta o caminho completo do arquivo
            var caminho = Path.Combine(pasta, nomeArquivo);


            //Salva a imagem
            //FileStream(); classe utilizando para realizar operaçoes de leitura e escrita em arquivos
            //FileMode.Create: cria um novo arquivo ou subscreve em arquivo existente  
            using (var stream = new FileStream(caminho, FileMode.Create))
            {
                //CopyToAsync(Stream):copia o conteúdo da foto enviada para o arquivo (que o usuario enviou: model.foto )envia para o arquivo
                await model.Foto.CopyToAsync(stream);
            }

            //Define o caminho da foto no banco de Dados
            usuario.CaminhoFoto = "/imgs/usuarios/" + nomeArquivo;

        }

        //Adiciona o usuário ao contexto
        _context.Usuario.Add(usuario);

        //Cria o registro especifico do aluno
        if (model.TipoUsuario == "Aluno")
        {
            Aluno aluno = new Aluno
            {
                IdAlunoNavigation = usuario,
                Matricula = model.Matricula,
                Celular = model.Celular,
                DataNascimento = model.DataNascimento!.Value,
                IdCurso = model.IdCurso!.Value,
                EmailVerificado = false
            };

            _context.Aluno.Add(aluno);

        }

        //Cria o registro especifico do adm
        if (model.TipoUsuario == "Administrador")
        {
            Administrador administrador = new Administrador
            {
                IdAdministradorNavigation = usuario,
                NIF = model.NIF!,
                NivelAcesso = 1
            };

            _context.Administrador.Add(administrador);
        }


        //Salva o usuário e seu respectivoperfil (adm ou aluno)
        await _context.SaveChangesAsync();

        //Armazena uma mensagem temporaria de sucesso
        //Podemos estilizar depois.
        TempData["Sucesso"] = "Usuário cadastrado com sucesso";

        return RedirectToAction("Index");

    }

    [HttpGet]
    public async Task<IActionResult> Index(string? busca, int? idCurso, string? TipoUsuario, bool? excluido)
    {

        //Cria a consulta dos úsusarios e seus relacionamentos (join)
        var consulta = _context.Usuario
        //carrega os dados do curso associado ao aluno
        //Include: carrega um relacioanemto direto da entidade principal(Usuario)
        .Include(u => u.Aluno)
        //ThenInclude:carrega um relacionamento da entidade incluida anteriormente(Aluno)
            .ThenInclude(a => a!.IdCursoNavigation)
        .Include(u => u.Administrador)
        //Asqueryable(): Permite construir a consulta antes de executa-la
        //Possibilita adicionar filtros, ordenações e outras condições antes de busca do banco de dados.
        .AsQueryable();
        //Se existir alguma coisa na Busca, vai procurar por email, nome ou curso
        if (!string.IsNullOrWhiteSpace(busca))
        {
            consulta = consulta.Where(u =>
            u.Nome.Contains(busca) ||
             u.Email.Contains(busca) ||
             (u.Aluno != null &&
              u.Aluno.IdCursoNavigation.Nome.Contains(busca))
            );
        }

        // Filtra pelo curso selecionado
        if(idCurso.HasValue)
        {
            consulta = consulta.Where(u =>
            u.Aluno != null &&
            u.Aluno.IdCurso == idCurso.Value
            );
        }
        // Filtra pelo tipo de usário
        if (TipoUsuario == "Aluno")
        {
            consulta = consulta.Where(u => u.Aluno != null);
        }
        else if(TipoUsuario == "Admiistrador")
        {
            consulta = consulta.Where(u => u.Administrador != null);
        }

        //Filtra pelo status do usuário

        if (excluido.HasValue)
        {
            consulta = consulta.Where(u => u.Excluido == excluido.Value);
        }

        // carrega os cursos disponíveis para o filtro
        await CarregarCursos();

        // Mantem os valores preenchidos nos campos de busca e filtros
        ViewBag.Busca = busca;
        ViewBag.IdCurso = idCurso;
        ViewBag.TipoUsuario = TipoUsuario;
        ViewBag.Excluido = excluido;

        // Executa a consulta e oredem os usuários pelo nome
        var usuarios = await consulta
        .OrderBy(u => u.Nome)
        .ToListAsync();

        // Retorna a visualização da index(listagem, de usuários), com os usuarios encontrados (com Filtro ou não).
        return View(usuarios);
    }

    [HttpPost]
    public async Task<IActionResult> Excluir(int id)
    {
        //Obtem o id do usuario autenticado
        var idUsuarioLogado = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if(idUsuarioLogado == id.ToString())
        {
            TempData["Erro"] = "Voce não pode excluir sua própria conta";
            return RedirectToAction("Index");
        }

        //Busca usuario pelo ID
        var usuario = await _context.Usuario.FirstOrDefaultAsync(u => u.IdUsuario == id);

        //Verifica se o usuario existe

        if (usuario == null)
        {
            return NotFound();
        }

        //Realiza a exclusão lógica do usário
        usuario.Excluido = true;

        //Salava a alteração no banco de dados
        await _context.SaveChangesAsync();

        //Define mensagem de sucesso
        TempData["Sucesso"] = "Usuário excluido com sucesso";

        //Redireciona para a listagem de usuário.
        return RedirectToAction("Index");
    }
}