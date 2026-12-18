using ClinicBooking.Application.Journal.Behaviors;
using ClinicBooking.Application.Journal.Patients;
using ClinicBooking.Application.Journal.Records;
using ClinicBooking.Application.Journal.Proposals;
using ClinicBooking.Domain.Journal;
using ClinicBooking.SharedKernel;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ClinicBooking.Application.Patients;

namespace ClinicBooking.Application.Journal;

public sealed class JournalApplicationMarker;

public static class JournalApplicationRegistration
{
    public static IServiceCollection AddJournalApplication(this IServiceCollection services)
    {
        services.AddMediatR(configuration =>
        {
            configuration.RegisterServicesFromAssemblyContaining<JournalApplicationMarker>();
            configuration.TypeEvaluator = type =>
                type.Namespace?.StartsWith("ClinicBooking.Application.Journal",
                    StringComparison.Ordinal) == true;
        });
        services.AddValidatorsFromAssemblyContaining<JournalApplicationMarker>();
        services.AddAutoMapper(configuration =>
            configuration.AddProfile<JournalPatientMappingProfile>());
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(PatientAccessAuditBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(AuthorizationBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(JournalValidationBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(TransactionBehavior<,>));
        services.TryAddScoped<IBookingPatientLookup, MissingBookingPatientLookup>();
        services.AddScoped<IProposedChangeExecutor, ProposedChangeExecutor>();
        services.AddScoped<IPlaceholderResolver, PlaceholderResolver>();
        services.AddScoped<IProposalDiffBuilder, ProposalDiffBuilder>();
        services.AddScoped<IProposalEntityDescriptorRegistry, ProposalEntityDescriptorRegistry>();
        services.AddScoped<IProposalSource, MediatorProposalSource>();
        AddCrud<JournalPatient>(services);
        AddCrud<Visit>(services);
        AddCrud<Diagnosis>(services);
        AddCrud<Medication>(services);
        AddCrud<Allergy>(services);
        AddCrud<Measurement>(services);
        AddCrud<JournalEntry>(services);
        AddCrud<Vaccination>(services);
        AddCrud<Procedure>(services);
        AddCrud<Referral>(services);
        AddCrud<Document>(services);
        AddUpdate<Visit>(services);
        AddUpdate<Diagnosis>(services);
        AddUpdate<Medication>(services);
        AddUpdate<Allergy>(services);
        AddUpdate<Measurement>(services);
        AddUpdate<Vaccination>(services);
        AddUpdate<Procedure>(services);
        AddUpdate<Referral>(services);
        AddUpdate<Document>(services);
        AddUpdate<JournalEntry>(services);
        AddRead<ChangeProposal>(services);
        return services;
    }

    private static void AddCrud<TEntity>(IServiceCollection services)
        where TEntity : Entity<Guid>
    {
        services.AddTransient<
            IRequestHandler<CreateJournalEntityCommand<TEntity>, Result<TEntity>>,
            CreateJournalEntityHandler<TEntity>>();
        services.AddTransient<
            IRequestHandler<GetJournalEntityByIdQuery<TEntity>, Result<TEntity>>,
            GetJournalEntityByIdHandler<TEntity>>();
        services.AddTransient<
            IRequestHandler<ListJournalEntitiesQuery<TEntity>, Result<PagedResult<TEntity>>>,
            ListJournalEntitiesHandler<TEntity>>();
        services.AddTransient<
            IRequestHandler<SoftDeleteJournalEntityCommand<TEntity>, Result<TEntity>>,
            SoftDeleteJournalEntityHandler<TEntity>>();
        services.AddTransient<IValidator<CreateJournalEntityCommand<TEntity>>,
            CreateJournalEntityCommandValidator<TEntity>>();
        services.AddTransient<IValidator<GetJournalEntityByIdQuery<TEntity>>,
            GetJournalEntityByIdQueryValidator<TEntity>>();
        services.AddTransient<IValidator<ListJournalEntitiesQuery<TEntity>>,
            ListJournalEntitiesQueryValidator<TEntity>>();
        services.AddTransient<IValidator<SoftDeleteJournalEntityCommand<TEntity>>,
            SoftDeleteJournalEntityCommandValidator<TEntity>>();
    }

    private static void AddUpdate<TEntity>(IServiceCollection services)
        where TEntity : Entity<Guid>
    {
        services.AddTransient<
            IRequestHandler<UpdateJournalEntityCommand<TEntity>, Result<TEntity>>,
            UpdateJournalEntityHandler<TEntity>>();
        services.AddTransient<IValidator<UpdateJournalEntityCommand<TEntity>>,
            UpdateJournalEntityCommandValidator<TEntity>>();
    }

    private static void AddRead<TEntity>(IServiceCollection services)
        where TEntity : Entity<Guid>
    {
        services.AddTransient<
            IRequestHandler<GetJournalEntityByIdQuery<TEntity>, Result<TEntity>>,
            GetJournalEntityByIdHandler<TEntity>>();
        services.AddTransient<
            IRequestHandler<ListJournalEntitiesQuery<TEntity>, Result<PagedResult<TEntity>>>,
            ListJournalEntitiesHandler<TEntity>>();
    }
}
