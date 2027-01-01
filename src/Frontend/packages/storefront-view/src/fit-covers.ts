/**
 * Brands upload what they have: a cut-out product, a product on a plain background, or a photo of a scene. Nothing in
 * the data says which, so this looks at each cover (`img[data-cover]`) when it has loaded, and the styles show it in the
 * way that suits it. Without JavaScript every cover stands on the floor as it is.
 *
 * - `cut-out` stands on the floor. `--fit` leaves out the empty space around it.
 * - `plain` has one colour around the product. The wall takes that colour, `--mat`, so no box shows.
 * - `photo` covers the wall.
 *
 * The storefront writes this function into its pages as text, so that it runs before the first image is shown. It must
 * not use anything from outside itself.
 */
export function fitCovers() {
  const fit = (image: HTMLImageElement) => {
    delete image.dataset.fit
    image.style.removeProperty('--fit')
    image.style.removeProperty('--mat')
    const shrink = 64 / Math.max(image.naturalWidth, image.naturalHeight)
    const width = Math.max(1, Math.round(image.naturalWidth * shrink))
    const height = Math.max(1, Math.round(image.naturalHeight * shrink))
    const canvas = document.createElement('canvas')
    canvas.width = width
    canvas.height = height
    const context = canvas.getContext('2d', { willReadFrequently: true })
    if (!context) return
    context.drawImage(image, 0, 0, width, height)
    const pixels = context.getImageData(0, 0, width, height).data
    const at = (x: number, y: number) => {
      const start = (y * width + x) * 4
      return Array.from(pixels.subarray(start, start + 4))
    }

    let clear = 0
    let [left, top, right, bottom] = [width, height, 0, 0]
    const edge: number[][] = []
    for (let y = 0; y < height; y++)
      for (let x = 0; x < width; x++) {
        const pixel = at(x, y)
        if (pixel[3]! < 128) clear++
        else {
          left = Math.min(left, x)
          top = Math.min(top, y)
          right = Math.max(right, x + 1)
          bottom = Math.max(bottom, y + 1)
        }
        // Not the lower edge, because products often touch it.
        if (y === 0 || x === 0 || x === width - 1) edge.push(pixel)
      }

    if (clear === width * height) return
    // More than the rounded corners of a photo.
    if (clear > width * height * 0.03) {
      // A small margin stays, because a brand may use it to show a small pack smaller than a large one.
      const room = Math.min(width / (right - left), height / (bottom - top))
      const scale = room > 1.35 ? room * 0.85 : 1
      const moveX = (0.5 - (left + right) / 2 / width) * scale * 100
      const moveY = (1 - bottom / height) * scale * 100
      image.style.setProperty(
        '--fit',
        `translate(${moveX.toFixed(1)}%, ${moveY.toFixed(1)}%) scale(${scale.toFixed(2)})`,
      )
      image.dataset.fit = 'cut-out'
      return
    }

    const middle = [0, 1, 2].map(
      (part) => edge.map((pixel) => pixel[part]!).sort((a, b) => a - b)[edge.length >> 1]!,
    )
    const same = edge.filter((pixel) =>
      middle.every((value, part) => Math.abs(pixel[part]! - value) < 20),
    )
    if (same.length < edge.length * 0.9) {
      image.dataset.fit = 'photo'
      return
    }
    image.style.setProperty('--mat', `rgb(${middle.join(' ')})`)
    image.dataset.fit = 'plain'
    // Which ink can be read on it.
    image.dataset.mat =
      middle[0]! * 0.299 + middle[1]! * 0.587 + middle[2]! * 0.114 > 140 ? 'light' : 'dark'
  }

  const tryFit = (image: EventTarget | null) => {
    if (!(image instanceof HTMLImageElement) || image.dataset.cover === undefined) return
    try {
      fit(image)
    } catch {
      // An image that cannot be read stays as it is.
    }
  }
  // `load` does not bubble, so this listens on the way down.
  document.addEventListener('load', ({ target }) => tryFit(target), true)
}
