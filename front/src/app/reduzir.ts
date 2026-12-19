// Os mesmos limites do FotosController.
const LADO_MAXIMO = 1600;
const TAMANHO_MAXIMO = 1_500_000;

/** Diminui a imagem no navegador e devolve um JPEG. */
export async function reduzir(arquivo: File): Promise<Blob> {
  // Já aplica a rotação que a câmera anota na foto.
  const imagem = await createImageBitmap(arquivo, { imageOrientation: 'from-image' });
  const escala = Math.min(1, LADO_MAXIMO / Math.max(imagem.width, imagem.height));

  const tela = document.createElement('canvas');
  tela.width = Math.max(1, Math.round(imagem.width * escala));
  tela.height = Math.max(1, Math.round(imagem.height * escala));

  const pincel = tela.getContext('2d')!;
  pincel.fillStyle = '#fff'; // JPEG não tem transparência
  pincel.fillRect(0, 0, tela.width, tela.height);
  pincel.drawImage(imagem, 0, 0, tela.width, tela.height);
  imagem.close();

  for (const qualidade of [0.82, 0.65, 0.5]) {
    const jpeg = await new Promise<Blob | null>((pronto) =>
      tela.toBlob(pronto, 'image/jpeg', qualidade),
    );
    if (jpeg && jpeg.size <= TAMANHO_MAXIMO) return jpeg;
  }
  throw new Error('Não foi possível reduzir a foto.');
}
