using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace VitaLink.Models;

public partial class VitaLinkContext : DbContext
{
    public VitaLinkContext()
    {
    }

    public VitaLinkContext(DbContextOptions<VitaLinkContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Gestor> Gestors { get; set; }

    public virtual DbSet<Historico> Historicos { get; set; }

    public virtual DbSet<Leito> Leitos { get; set; }

    public virtual DbSet<Transferencium> Transferencia { get; set; }

    public virtual DbSet<UnidadeSaude> UnidadeSaudes { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        => optionsBuilder.UseSqlServer("Name=ConexaoSqlServer");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Gestor>(entity =>
        {
            entity.HasKey(e => e.IdGestor).HasName("PK__Gestor__3BBF7379B76BE11E");

            entity.ToTable("Gestor");

            entity.HasIndex(e => e.Email, "UQ__Gestor__A9D10534D1253328").IsUnique();

            entity.Property(e => e.IdGestor).HasColumnName("Id_Gestor");
            entity.Property(e => e.Email).HasMaxLength(150);
            entity.Property(e => e.IdUniPresente).HasColumnName("Id_UniPresente");
            entity.Property(e => e.NomeGestor)
                .HasMaxLength(100)
                .HasColumnName("Nome_Gestor");
            entity.Property(e => e.Perfil).HasMaxLength(20);
            entity.Property(e => e.SenhaHash)
                .HasMaxLength(255)
                .HasColumnName("Senha_Hash");

            entity.HasOne(d => d.IdUniPresenteNavigation).WithMany(p => p.Gestors)
                .HasForeignKey(d => d.IdUniPresente)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_Gestor_Unidade");
        });

        modelBuilder.Entity<Historico>(entity =>
        {
            entity.HasKey(e => e.IdHistorico).HasName("PK__Historic__AAE1D46DA2D283B5");

            entity.ToTable("Historico");

            entity.Property(e => e.IdHistorico).HasColumnName("Id_Historico");
            entity.Property(e => e.DataHora)
                .HasDefaultValueSql("(getdate())")
                .HasColumnName("Data_Hora");
            entity.Property(e => e.IdGestor).HasColumnName("Id_Gestor");
            entity.Property(e => e.IdTransferencia).HasColumnName("Id_Transferencia");
            entity.Property(e => e.StatusAntigo)
                .HasMaxLength(25)
                .HasColumnName("Status_Antigo");
            entity.Property(e => e.StatusNovo)
                .HasMaxLength(25)
                .HasColumnName("Status_Novo");

            entity.HasOne(d => d.IdGestorNavigation).WithMany(p => p.Historicos)
                .HasForeignKey(d => d.IdGestor)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_Hist_Gestor");

            entity.HasOne(d => d.IdTransferenciaNavigation).WithMany(p => p.Historicos)
                .HasForeignKey(d => d.IdTransferencia)
                .HasConstraintName("fk_Hist_Transf");
        });

        modelBuilder.Entity<Leito>(entity =>
        {
            entity.HasKey(e => e.IdLeito).HasName("PK__Leito__0530A2CFFF8AC422");

            entity.ToTable("Leito");

            entity.HasIndex(e => new { e.IdHospital, e.Especialidade }, "uq_Hospital_Especialidade").IsUnique();

            entity.Property(e => e.IdLeito).HasColumnName("Id_Leito");
            entity.Property(e => e.Especialidade).HasMaxLength(60);
            entity.Property(e => e.IdHospital).HasColumnName("Id_Hospital");

            entity.HasOne(d => d.IdHospitalNavigation).WithMany(p => p.Leitos)
                .HasForeignKey(d => d.IdHospital)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_Leito_Hospital");
        });

        modelBuilder.Entity<Transferencium>(entity =>
        {
            entity.HasKey(e => e.IdTransferencia).HasName("PK__Transfer__CB1DA38E238A3161");

            entity.Property(e => e.IdTransferencia).HasColumnName("Id_Transferencia");
            entity.Property(e => e.CriadoEm)
                .HasDefaultValueSql("(getdate())")
                .HasColumnName("Criado_Em");
            entity.Property(e => e.Especialidade).HasMaxLength(60);
            entity.Property(e => e.FreqCardiaca).HasColumnName("Freq_Cardiaca");
            entity.Property(e => e.IdLeito).HasColumnName("Id_Leito");
            entity.Property(e => e.IdUpa).HasColumnName("Id_Upa");
            entity.Property(e => e.Iniciais).HasMaxLength(15);
            entity.Property(e => e.Risco).HasMaxLength(20);
            entity.Property(e => e.Status)
                .HasMaxLength(25)
                .HasDefaultValueSql("('Solicitado')");

            entity.HasOne(d => d.IdLeitoNavigation).WithMany(p => p.Transferencia)
                .HasForeignKey(d => d.IdLeito)
                .HasConstraintName("fk_Transf_Leito");

            entity.HasOne(d => d.IdUpaNavigation).WithMany(p => p.Transferencia)
                .HasForeignKey(d => d.IdUpa)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_Transf_Upa");
        });

        modelBuilder.Entity<UnidadeSaude>(entity =>
        {
            entity.HasKey(e => e.IdUnidade).HasName("PK__Unidade___D61D37F488D7D087");

            entity.ToTable("Unidade_Saude");

            entity.Property(e => e.IdUnidade).HasColumnName("Id_Unidade");
            entity.Property(e => e.Cidade).HasMaxLength(80);
            entity.Property(e => e.NomeUnidade)
                .HasMaxLength(120)
                .HasColumnName("Nome_Unidade");
            entity.Property(e => e.Tipo).HasMaxLength(20);
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
