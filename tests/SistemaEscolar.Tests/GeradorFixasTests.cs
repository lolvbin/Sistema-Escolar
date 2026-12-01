using SistemaEscolar.Data;

namespace SistemaEscolar.Tests;

// Aulas travadas (fixas): o gerador não mexe nelas e preenche só o resto
public class GeradorFixasTests
{
    // Turno da manhã: aulas nas ordens 0, 1, (2 = intervalo), 3, 4, 5 → ids 1..5
    static readonly List<SlotAula> Manha = new() { new(1, Turno.Manha, 0), new(2, Turno.Manha, 1), new(3, Turno.Manha, 3), new(4, Turno.Manha, 4), new(5, Turno.Manha, 5) };

    static EntradaGerador Nova(int semente = 1)
    {
        var e = new EntradaGerador { MaxSeguidas = 3, MaxPorDia = 2, Semente = semente };
        e.Slots.AddRange(Manha);
        return e;
    }
    static void Turma(EntradaGerador e, int id) => e.SlotsDaTurma[id] = Manha.Select(s => s.Id).ToList();
    static void Pede(EntradaGerador e, int turma, int disc, int? prof, int carga) => e.Pedidos.Add(new PedidoAula(turma, disc, prof, carga));
    static void Fixa(EntradaGerador e, int turma, int dia, int slot, int disc, int? prof) => e.Fixas.Add(new AulaProposta(turma, dia, slot, disc, prof));

    static List<Violacao> Confere(EntradaGerador e, ResultadoGerador r) =>
        GeradorHorario.Verificar(r.Aulas, e.Slots, e.Indisponiveis, e.Ocupados, e.MaxSeguidas, e.MaxPorDia);

    static bool Tem(ResultadoGerador r, int turma, int dia, int slot, int disc) =>
        r.Aulas.Any(a => a.TurmaId == turma && a.Dia == dia && a.SlotId == slot && a.DisciplinaId == disc);

    [Fact] public void Aula_fixa_fica_onde_esta_e_conta_na_carga_da_disciplina()
    {
        var e = Nova(); Turma(e, 1);
        for (int d = 1; d <= 5; d++) Pede(e, 1, d, d, 5);
        Fixa(e, 1, 3, 4, 1, 1);   // quarta, 4º horário, disciplina 1
        var r = GeradorHorario.Gerar(e);
        Assert.True(r.Completo);
        Assert.True(Tem(r, 1, 3, 4, 1));
        Assert.Equal(25, r.Aulas.Count);
        Assert.Equal(5, r.Aulas.Count(a => a.DisciplinaId == 1));   // a fixa é uma das 5, não uma a mais
        Assert.Empty(Confere(e, r));
    }

    [Fact] public void Aula_fixa_ocupa_o_professor_nas_outras_turmas()
    {
        var e = Nova(); Turma(e, 1); Turma(e, 2);
        for (int d = 1; d <= 5; d++) { Pede(e, 1, d, d, 5); Pede(e, 2, d, d, 5); }   // os mesmos 5 professores nas duas turmas
        Fixa(e, 1, 1, 1, 1, 1);                       // segunda, 1º horário, turma 1, professor 1
        var r = GeradorHorario.Gerar(e);
        Assert.True(r.Completo);
        Assert.True(Tem(r, 1, 1, 1, 1));
        Assert.DoesNotContain(r.Aulas, a => a.TurmaId == 2 && a.ProfessorId == 1 && a.Dia == 1 && a.SlotId == 1);
        Assert.Empty(Confere(e, r));
    }

    [Theory]
    [InlineData(1)] [InlineData(2)] [InlineData(3)] [InlineData(4)] [InlineData(5)] [InlineData(6)] [InlineData(7)] [InlineData(8)]
    public void Varias_fixas_em_varias_turmas_sao_mantidas_e_a_grade_fecha(int semente)
    {
        var e = Nova(semente); Turma(e, 1); Turma(e, 2);
        for (int d = 1; d <= 5; d++) { Pede(e, 1, d, d, 5); Pede(e, 2, d, d, 5); }   // 5 professores compartilhados
        Fixa(e, 1, 2, 3, 1, 1); Fixa(e, 2, 4, 1, 3, 3); Fixa(e, 1, 5, 5, 5, 5); Fixa(e, 2, 1, 2, 2, 2);
        var r = GeradorHorario.Gerar(e);
        Assert.True(r.Completo);
        foreach (var f in e.Fixas) Assert.True(Tem(r, f.TurmaId, f.Dia, f.SlotId, f.DisciplinaId), $"fixa perdida: turma {f.TurmaId} dia {f.Dia} horário {f.SlotId}");
        Assert.Equal(50, r.Aulas.Count);
        for (int t = 1; t <= 2; t++) for (int d = 1; d <= 5; d++) Assert.Equal(5, r.Aulas.Count(a => a.TurmaId == t && a.DisciplinaId == d));
        Assert.Empty(Confere(e, r));
    }

    [Fact] public void Disciplina_so_com_aula_fixa_vira_uma_aula_da_grade()
    {
        var e = Nova(); Turma(e, 1);
        Pede(e, 1, 1, 1, 5);
        Fixa(e, 1, 2, 1, 9, null);   // disciplina 9 não tem "aulas por semana", mas tem uma aula travada
        var r = GeradorHorario.Gerar(e);
        Assert.True(Tem(r, 1, 2, 1, 9));
        Assert.Equal(1, r.Aulas.Count(a => a.DisciplinaId == 9));
        Assert.Equal(5, r.Aulas.Count(a => a.DisciplinaId == 1));
    }

    [Fact] public void Mais_fixas_que_a_carga_prevista_aumentam_a_carga()
    {
        var e = Nova(); Turma(e, 1);
        Pede(e, 1, 1, 1, 1);
        Fixa(e, 1, 1, 1, 1, 1); Fixa(e, 1, 3, 1, 1, 1);   // duas travadas para uma disciplina com carga 1
        var r = GeradorHorario.Gerar(e);
        Assert.Equal(2, r.Aulas.Count(a => a.DisciplinaId == 1));
        Assert.True(Tem(r, 1, 1, 1, 1)); Assert.True(Tem(r, 1, 3, 1, 1));
    }

    [Fact] public void Dia_com_aula_fixa_pode_ficar_com_horario_vago_sem_contar_como_lacuna()
    {
        var e = Nova(); Turma(e, 1);
        Pede(e, 1, 1, 1, 3); Pede(e, 1, 2, 2, 3);
        Fixa(e, 1, 1, 5, 1, 1);   // segunda, último horário: sozinha no fim, os horários antes ficam vagos se nada mais vier
        var r = GeradorHorario.Gerar(e);
        Assert.True(r.Completo);
        Assert.True(Tem(r, 1, 1, 5, 1));
        Assert.Equal(6, r.Aulas.Count);
        Assert.Empty(Confere(e, r));
    }

    [Fact] public void Dias_sem_fixa_continuam_sem_lacuna()
    {
        var e = Nova(); Turma(e, 1);
        Pede(e, 1, 1, 1, 5); Pede(e, 1, 2, 2, 5); Pede(e, 1, 3, 3, 3);
        Fixa(e, 1, 1, 5, 1, 1);
        var r = GeradorHorario.Gerar(e);
        Assert.True(r.Completo);
        foreach (var dia in r.Aulas.Where(a => a.Dia != 1).GroupBy(a => a.Dia))
        {
            var ids = dia.Select(a => a.SlotId).OrderBy(i => i).ToList();
            Assert.Equal(Enumerable.Range(1, ids.Count).ToList(), ids);
        }
    }

    [Fact] public void Fixa_em_horario_que_a_turma_nao_tem_e_ignorada()
    {
        var e = Nova(); Turma(e, 1);
        Pede(e, 1, 1, 1, 5);
        Fixa(e, 1, 1, 99, 1, 1);   // horário 99 não é do turno
        var r = GeradorHorario.Gerar(e);
        Assert.Equal(5, r.Aulas.Count);
        Assert.DoesNotContain(r.Aulas, a => a.SlotId == 99);
    }

    [Fact] public void Fixa_respeita_o_calculo_de_excesso_do_professor()
    {
        // professor 1 tem 5 horários livres no total (indisponível no resto) e uma aula fixa já usa um deles: só cabem mais 4
        var e = Nova(); Turma(e, 1);
        Pede(e, 1, 1, 1, 6);
        for (int d = 1; d <= 5; d++) foreach (var s in Manha) if (!(d == 1 && s.Id <= 5)) e.Indisponiveis.Add((1, d, s.Id));   // livre só na segunda
        Fixa(e, 1, 1, 1, 1, 1);
        var r = GeradorHorario.Gerar(e);
        Assert.True(Tem(r, 1, 1, 1, 1));
        Assert.Empty(Confere(e, r));
        Assert.True(r.Aulas.Count(a => a.DisciplinaId == 1) <= 5);
        Assert.False(r.Completo);
    }
}
