using Bibliotec_MVC___manha.Data;
using Bibliotec_MVC___manha.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Internal;

namespace Bibliotec_MVC___manha.Controllers;
[Authorize(Roles  = "Administrador")]
public class UsuarioController : Controller
{
    private readonly AppDbContext _context;

    //Permite acessar as informalçoes do ambiente da aplicação, como o caminho da pasta wwroot

    private readonly IWebHostEnvironment _enviroment;

    private readonly IPasswordHasher<Usuario> _passordHasher;

    public  UsuarioController(AppDbContext context, IWebHostEnvironment enviroement, IPasswordHasher<Usuario> passwordHasher)
    {
        _context  = context;
        _enviroment = enviroement;
        _passordHasher = passwordHasher;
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
        if(model.TipoUsuario != "Aluno" && model.TipoUsuario != "Administrador")
        {
            ModelState.AddModelError("TipoUsuario", "Tipo de usuario Invalido.");
        }

        bool emailExiste = await _context.Usuario.AnyAsync(u => u.Email == model.Email);

        if(emailExiste)
        {
            ModelState.AddModelError("Email", "Este e-mail já está cadastrado.");
        }
        //valida campos especificos de aluno

        if(model.TipoUsuario == "Aluno")
        {
            //valida se o campo está vazio ou se possui espaço em branco
            if(string.IsNullOrWhiteSpace (model.Matricula))
            {
                ModelState.AddModelError("Matricula", "Informe a matrícula");
            }
            else
            {
                bool matriculaExiste = await _context.Aluno.AnyAsync(a=> a.Matricula == model.Matricula);
                if(matriculaExiste)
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

            bool cursoExiste = await _context.Curso.AnyAsync(c=> c.IdCurso == model.IdCurso);

            if(!cursoExiste)
            {
                ModelState.AddModelError("Inicio", "Selecione um curso válido");
            }
        }
    }
 }