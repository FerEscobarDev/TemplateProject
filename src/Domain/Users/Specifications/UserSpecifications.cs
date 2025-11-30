using System.Linq.Expressions;
using TemplateProject.SharedKernel;

namespace TemplateProject.Domain.Users.Specifications;

public class ActiveUsersSpecification : Specification<User>
{
    public override Expression<Func<User, bool>> ToExpression()
    {
        return user => user.IsActive;
    }
}

public class ConfirmedEmailUsersSpecification : Specification<User>
{
    public override Expression<Func<User, bool>> ToExpression()
    {
        return user => user.EmailConfirmed;
    }
}

public class TwoFactorEnabledUsersSpecification : Specification<User>
{
    public override Expression<Func<User, bool>> ToExpression()
    {
        return user => user.TwoFactorEnabled;
    }
}

public class UsersByEmailSpecification : Specification<User>
{
    private readonly string _email;

    public UsersByEmailSpecification(string email)
    {
        _email = email.ToLowerInvariant();
    }

    public override Expression<Func<User, bool>> ToExpression()
    {
        return user => user.Email.Value == _email;
    }
}

public class UsersByUserNameSpecification : Specification<User>
{
    private readonly string _userName;

    public UsersByUserNameSpecification(string userName)
    {
        _userName = userName;
    }

    public override Expression<Func<User, bool>> ToExpression()
    {
        return user => user.UserName.Value == _userName;
    }
}

public class UsersCreatedAfterSpecification : Specification<User>
{
    private readonly DateTime _date;

    public UsersCreatedAfterSpecification(DateTime date)
    {
        _date = date;
    }

    public override Expression<Func<User, bool>> ToExpression()
    {
        return user => user.CreatedAt >= _date;
    }
}

public class UsersWithNameContainingSpecification : Specification<User>
{
    private readonly string _searchTerm;

    public UsersWithNameContainingSpecification(string searchTerm)
    {
        _searchTerm = searchTerm.ToLowerInvariant();
    }

    public override Expression<Func<User, bool>> ToExpression()
    {
        return user => user.PersonName.FirstName.ToLower().Contains(_searchTerm) ||
                      user.PersonName.LastName.ToLower().Contains(_searchTerm);
    }
}

// Especificaciones compuestas para casos de uso comunes
public static class CommonUserSpecifications
{
    public static Specification<User> ActiveAndConfirmed =>
        new ActiveUsersSpecification() & new ConfirmedEmailUsersSpecification();

    public static Specification<User> CanLogin =>
        new ActiveUsersSpecification() & new ConfirmedEmailUsersSpecification();

    public static Specification<User> ReadyForTwoFactor =>
        new ActiveUsersSpecification() & new ConfirmedEmailUsersSpecification() & !new TwoFactorEnabledUsersSpecification();
}
