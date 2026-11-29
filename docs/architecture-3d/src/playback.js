// One clock drives the mesh, its label and the moment a transaction step takes effect.
export class Playback {
  constructor(length, duration = 2600) {
    this.duration = duration;
    this.speed = 1;
    this.reset(length);
  }
  reset(length = this.length) {
    this.length = length;
    this.index = -1;
    this.progress = 0;
    this.running = false;
    this.lastTime = null;
  }
  seek(index) {
    this.index = Math.max(-1, Math.min(index, this.length - 1));
    this.progress = this.index < 0 ? 0 : 1;
    this.running = false;
    this.lastTime = null;
  }
  play(time) {
    if (this.running || !this.length) return;
    if (this.index < 0 || (this.progress === 1 && this.index === this.length - 1)) {
      this.index = 0;
      this.progress = 0;
    } else if (this.progress === 1) {
      this.index++;
      this.progress = 0;
    }
    this.running = true;
    this.lastTime = time;
  }
  advance(time) {
    if (!this.running) return;
    const elapsed = Math.max(0, time - this.lastTime);
    this.lastTime = time;
    const total = this.progress + elapsed * this.speed / this.duration;
    if (this.index + total >= this.length) {
      this.index = this.length - 1;
      this.progress = 1;
      this.running = false;
      this.lastTime = null;
      return;
    }
    this.index += Math.floor(total);
    this.progress = total % 1;
  }
  pause(time) {
    this.advance(time);
    this.freeze();
  }
  // Picking the mesh freezes the last painted frame, even between animation frames.
  freeze() {
    this.running = false;
    this.lastTime = null;
  }
  setSpeed(speed, time) {
    if (!Number.isFinite(speed) || speed <= 0) throw new RangeError('Speed must be positive');
    this.advance(time);
    this.speed = speed;
  }
  get settledThrough() {
    return this.index < 0 || this.progress === 1 ? this.index : this.index - 1;
  }
}
