/** Only for an image that the published storefront of the brand shows. */
export const shopImageUrl = ({ brandId }: { brandId: string }, imageId: string) =>
  `/api/v1/public/brands/${brandId}/storefront/images/${imageId}`
