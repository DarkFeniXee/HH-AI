using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using Pomelo.EntityFrameworkCore.MySql.Scaffolding.Internal;

namespace hr_api.Models;

public partial class AppDbContext : DbContext
{
    public AppDbContext()
    {
    }

    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Candidate> Candidates { get; set; }

    public virtual DbSet<Evaluation> Evaluations { get; set; }

    public virtual DbSet<Template> Templates { get; set; }

    public virtual DbSet<Vacancy> Vacancies { get; set; }

//     protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
// #warning To protect potentially sensitive information in your connection string, you should move it out of source code. You can avoid scaffolding the connection string by using the Name= syntax to read it from configuration - see https://go.microsoft.com/fwlink/?linkid=2131148. For more guidance on storing connection strings, see https://go.microsoft.com/fwlink/?LinkId=723263.
//         => optionsBuilder.UseMySql("server=localhost;database=hr_ai;user=root;password=0305ramazan", Microsoft.EntityFrameworkCore.ServerVersion.Parse("9.5.0-mysql"));

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder
            .UseCollation("utf8mb4_unicode_ci")
            .HasCharSet("utf8mb4");

        modelBuilder.Entity<Candidate>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("candidates");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("timestamp")
                .HasColumnName("created_at");
            entity.Property(e => e.Email)
                .HasMaxLength(255)
                .HasColumnName("email");
            entity.Property(e => e.FullName)
                .HasMaxLength(255)
                .HasColumnName("full_name");
            entity.Property(e => e.HhResumeUrl)
                .HasMaxLength(500)
                .HasColumnName("hh_resume_url");
            entity.Property(e => e.RawResume)
                .HasColumnType("text")
                .HasColumnName("raw_resume");
            entity.Property(e => e.Telegram)
                .HasMaxLength(100)
                .HasColumnName("telegram");
            entity.Property(e => e.Whatsapp)
                .HasMaxLength(100)
                .HasColumnName("whatsapp");
        });

        modelBuilder.Entity<Evaluation>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("evaluations");

            entity.HasIndex(e => e.CandidateId, "candidate_id");

            entity.HasIndex(e => e.VacancyId, "vacancy_id");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.AiSummary)
                .HasColumnType("text")
                .HasColumnName("ai_summary");
            entity.Property(e => e.CandidateId).HasColumnName("candidate_id");
            entity.Property(e => e.CoverLetter)
                .HasColumnType("text")
                .HasColumnName("cover_letter");
            entity.Property(e => e.RecruiterNotes)
                .HasColumnType("text")
                .HasColumnName("recruiter_notes");
            entity.Property(e => e.RelevanceScore).HasColumnName("relevance_score");
            entity.Property(e => e.Status)
                .HasDefaultValueSql("'new'")
                .HasColumnType("enum('new','invited','rejected')")
                .HasColumnName("status");
            entity.Property(e => e.UpdatedAt)
                .ValueGeneratedOnAddOrUpdate()
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("timestamp")
                .HasColumnName("updated_at");
            entity.Property(e => e.VacancyId).HasColumnName("vacancy_id");

            entity.HasOne(d => d.Candidate).WithMany(p => p.Evaluations)
                .HasForeignKey(d => d.CandidateId)
                .HasConstraintName("evaluations_ibfk_2");

            entity.HasOne(d => d.Vacancy).WithMany(p => p.Evaluations)
                .HasForeignKey(d => d.VacancyId)
                .HasConstraintName("evaluations_ibfk_1");
        });

        modelBuilder.Entity<Template>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("templates");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Content)
                .HasColumnType("text")
                .HasColumnName("content");
            entity.Property(e => e.Language)
                .HasDefaultValueSql("'ru'")
                .HasColumnType("enum('ru','en')")
                .HasColumnName("language");
            entity.Property(e => e.Title)
                .HasMaxLength(255)
                .HasColumnName("title");
            entity.Property(e => e.Type)
                .HasColumnType("enum('rejection','invitation','recommendation')")
                .HasColumnName("type");
            entity.Property(e => e.UpdatedAt)
                .ValueGeneratedOnAddOrUpdate()
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("timestamp")
                .HasColumnName("updated_at");
        });

        modelBuilder.Entity<Vacancy>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("vacancies");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("timestamp")
                .HasColumnName("created_at");
            entity.Property(e => e.Language)
                .HasDefaultValueSql("'ru'")
                .HasColumnType("enum('ru','en')")
                .HasColumnName("language");
            entity.Property(e => e.ParsedCriteria)
                .HasColumnType("json")
                .HasColumnName("parsed_criteria");
            entity.Property(e => e.RawDescription)
                .HasColumnType("text")
                .HasColumnName("raw_description");
            entity.Property(e => e.Title)
                .HasMaxLength(255)
                .HasColumnName("title");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
