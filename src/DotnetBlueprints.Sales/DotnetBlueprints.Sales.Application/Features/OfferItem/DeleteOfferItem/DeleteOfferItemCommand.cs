using DotnetBlueprints.Sales.Application.Interfaces;
using DotnetBlueprints.SharedKernel.Exceptions;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DotnetBlueprints.Sales.Application.Features.OfferItem.Delete;

public class DeleteOfferItemCommand : IRequest<Unit>
{
    /// <summary>
    /// Gets or sets the unique identifier of the offer item to delete.
    /// </summary>
    public Guid OfferItemId { get; set; }

    /// <summary>
    /// Gets or sets the user who deletes the offer item.
    /// </summary>
    public string DeletedBy { get; set; } = string.Empty;
}

public class DeleteOfferItemCommandHandler : IRequestHandler<DeleteOfferItemCommand, Unit>
{
    private readonly ISalesDbContext _context;

    public DeleteOfferItemCommandHandler(ISalesDbContext context)
    {
        _context = context;
    }

    public async Task<Unit> Handle(DeleteOfferItemCommand request, CancellationToken cancellationToken)
    {
        var offerItem = await _context.OfferItems.FindAsync(new object[] { request.OfferItemId }, cancellationToken);

        if (offerItem == null || offerItem.IsDeleted)
            throw new NotFoundException(nameof(offerItem), request.OfferItemId);

        offerItem.Delete(request.DeletedBy);

        await _context.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}