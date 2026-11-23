/**
 * FleetVision 3D Car Image Sequence Renderer
 * Uses 300 pre-rendered frames of the 3D BMW M6 to provide seamless 60fps canvas animation & 360-rotation
 */
class Car3DPlayer {
  constructor(canvasId, options = {}) {
    this.canvas = document.getElementById(canvasId);
    if (!this.canvas) return;

    this.ctx = this.canvas.getContext('2d');
    this.totalFrames = options.totalFrames || 300;
    this.framePrefix = options.framePrefix || '/images/3d-car-sequence/ezgif-frame-';
    this.fps = options.fps || 30;
    this.autoRotate = options.autoRotate !== false;
    this.interactive = options.interactive !== false;

    this.currentFrame = 1;
    this.images = [];
    this.imagesLoaded = 0;
    this.isPlaying = true;
    this.lastFrameTime = 0;
    this.frameInterval = 1000 / this.fps;

    this.isDragging = false;
    this.startX = 0;
    this.startFrame = 1;

    this.init();
  }

  init() {
    this.resizeCanvas();
    window.addEventListener('resize', () => this.resizeCanvas());

    this.preloadFrames();
    this.bindEvents();
    requestAnimationFrame((t) => this.renderLoop(t));
  }

  resizeCanvas() {
    if (!this.canvas) return;
    const rect = this.canvas.parentElement.getBoundingClientRect();
    this.canvas.width = rect.width || 1280;
    this.canvas.height = rect.height || 720;
    this.drawCurrentFrame();
  }

  pad(num, size = 3) {
    let s = num + '';
    while (s.length < size) s = '0' + s;
    return s;
  }

  preloadFrames() {
    for (let i = 1; i <= this.totalFrames; i++) {
      const img = new Image();
      img.src = `${this.framePrefix}${this.pad(i)}.jpg`;
      img.onload = () => {
        this.imagesLoaded++;
        if (i === 1) this.drawCurrentFrame();
      };
      this.images.push(img);
    }
  }

  drawCurrentFrame() {
    if (!this.ctx || !this.images[this.currentFrame - 1]) return;
    const img = this.images[this.currentFrame - 1];
    if (!img.complete) return;

    const cw = this.canvas.width;
    const ch = this.canvas.height;
    this.ctx.clearRect(0, 0, cw, ch);

    // Cover scale
    const hRatio = cw / img.naturalWidth;
    const vRatio = ch / img.naturalHeight;
    const ratio = Math.max(hRatio, vRatio);
    const centerShiftX = (cw - img.naturalWidth * ratio) / 2;
    const centerShiftY = (ch - img.naturalHeight * ratio) / 2;

    this.ctx.drawImage(
      img,
      0, 0, img.naturalWidth, img.naturalHeight,
      centerShiftX, centerShiftY, img.naturalWidth * ratio, img.naturalHeight * ratio
    );
  }

  bindEvents() {
    if (!this.interactive) return;

    this.canvas.addEventListener('mousedown', (e) => {
      this.isDragging = true;
      this.startX = e.clientX;
      this.startFrame = this.currentFrame;
      this.autoRotate = false;
    });

    window.addEventListener('mousemove', (e) => {
      if (!this.isDragging) return;
      const deltaX = e.clientX - this.startX;
      const frameDelta = Math.floor(deltaX / 3);
      let nextFrame = (this.startFrame - frameDelta) % this.totalFrames;
      if (nextFrame <= 0) nextFrame += this.totalFrames;
      this.currentFrame = nextFrame;
      this.drawCurrentFrame();
    });

    window.addEventListener('mouseup', () => {
      if (this.isDragging) {
        this.isDragging = false;
        setTimeout(() => { this.autoRotate = true; }, 3000);
      }
    });

    // Touch support
    this.canvas.addEventListener('touchstart', (e) => {
      if (e.touches.length === 1) {
        this.isDragging = true;
        this.startX = e.touches[0].clientX;
        this.startFrame = this.currentFrame;
        this.autoRotate = false;
      }
    });

    window.addEventListener('touchmove', (e) => {
      if (!this.isDragging || e.touches.length !== 1) return;
      const deltaX = e.touches[0].clientX - this.startX;
      const frameDelta = Math.floor(deltaX / 4);
      let nextFrame = (this.startFrame - frameDelta) % this.totalFrames;
      if (nextFrame <= 0) nextFrame += this.totalFrames;
      this.currentFrame = nextFrame;
      this.drawCurrentFrame();
    });

    window.addEventListener('touchend', () => {
      if (this.isDragging) {
        this.isDragging = false;
        setTimeout(() => { this.autoRotate = true; }, 3000);
      }
    });
  }

  renderLoop(timestamp) {
    if (!this.lastFrameTime) this.lastFrameTime = timestamp;
    const elapsed = timestamp - this.lastFrameTime;

    if (elapsed > this.frameInterval) {
      this.lastFrameTime = timestamp - (elapsed % this.frameInterval);
      if (this.autoRotate && !this.isDragging) {
        this.currentFrame = (this.currentFrame % this.totalFrames) + 1;
        this.drawCurrentFrame();
      }
    }

    requestAnimationFrame((t) => this.renderLoop(t));
  }
}

window.Car3DPlayer = Car3DPlayer;
