// O jsdom conhece o <dialog>, mas não tem o showModal nem o close. O substituto só abre, fecha e avisa. Prender o foco, devolvê-lo
// e ouvir o Esc são trabalho do navegador, e nenhum teste daqui os confere.
HTMLDialogElement.prototype.showModal = function () {
  this.open = true
}

HTMLDialogElement.prototype.close = function () {
  if (this.open) {
    this.open = false
    this.dispatchEvent(new Event('close'))
  }
}
