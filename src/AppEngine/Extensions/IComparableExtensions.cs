using AppEngine.Enums;

namespace AppEngine.Extensions;

/// <summary>
/// Provides range comparison extension methods for comparable values.
/// </summary>
public static class IComparableExtensions
{
    extension<T>(T value) where T : struct, IComparable<T>
    {
        /// <summary>
        /// Determines whether the value lies between two bounds.
        /// </summary>
        /// <param name="lowerValue">The lower bound.</param>
        /// <param name="upperValue">The upper bound.</param>
        /// <param name="boundaryType">Which bounds are included in the comparison.</param>
        /// <param name="comparer">Optional comparer; the default comparer is used when <see langword="null"/>.</param>
        /// <returns><see langword="true"/> if the value is within the range.</returns>
        public bool IsBetween(T lowerValue, T upperValue, BoundaryType boundaryType = BoundaryType.Inclusive, Comparer<T>? comparer = default)
        {
            var valueComparer = comparer ?? Comparer<T>.Default;

            return boundaryType switch
            {
                BoundaryType.Inclusive => valueComparer.Compare(value, lowerValue) >= 0 && valueComparer.Compare(value, upperValue) <= 0,
                BoundaryType.LowerInclusive or BoundaryType.UpperExclusive => valueComparer.Compare(value, lowerValue) >= 0 && valueComparer.Compare(value, upperValue) < 0,
                BoundaryType.UpperInclusive or BoundaryType.LowerExclusive => valueComparer.Compare(value, lowerValue) > 0 && valueComparer.Compare(value, upperValue) <= 0,
                BoundaryType.Exclusive => valueComparer.Compare(value, lowerValue) > 0 && valueComparer.Compare(value, upperValue) < 0,
                _ => throw new ArgumentOutOfRangeException(nameof(boundaryType), boundaryType, "Invalid boundary type specified.")
            };
        }
    }

    extension<T>(IComparable<T> value)
    {
        /// <summary>
        /// Determines whether the value lies between two bounds.
        /// </summary>
        /// <param name="lowerValue">The lower bound.</param>
        /// <param name="upperValue">The upper bound.</param>
        /// <param name="boundaryType">Which bounds are included in the comparison.</param>
        /// <returns><see langword="true"/> if the value is within the range.</returns>
        public bool IsBetween(T lowerValue, T upperValue, BoundaryType boundaryType = BoundaryType.Inclusive)
        {
            return boundaryType switch
            {
                BoundaryType.Inclusive => value.CompareTo(lowerValue) >= 0 && value.CompareTo(upperValue) <= 0,
                BoundaryType.LowerInclusive or BoundaryType.UpperExclusive => value.CompareTo(lowerValue) >= 0 && value.CompareTo(upperValue) < 0,
                BoundaryType.UpperInclusive or BoundaryType.LowerExclusive => value.CompareTo(lowerValue) > 0 && value.CompareTo(upperValue) <= 0,
                BoundaryType.Exclusive => value.CompareTo(lowerValue) > 0 && value.CompareTo(upperValue) < 0,
                _ => throw new ArgumentOutOfRangeException(nameof(boundaryType), boundaryType, "Invalid boundary type specified.")
            };
        }
    }
}