// What's won, and where it stands. Nothing to look at in here: `node test.js` checks it.
(function () {
  'use strict';
  const WINS = [1, 5, 10, 25, 50, 75, 100, 150, 250];

  class Trophies {
    /** wins: matches won online against a person. place[spot] is the trophy that stands there, won or not. seen: which have been unveiled. */
    constructor(wins = 0, place = null) {
      this.wins = Math.max(0, Math.min(999, wins | 0)); this.place = Trophies.fits(place) ? place.slice() : WINS.map((_, i) => i); this.seen = new Set(WINS.map((_, i) => i).filter(i => this.has(i)));
    }
    static fits(p) { return Array.isArray(p) && p.length === WINS.length && WINS.every((_, i) => p.includes(i)) }
    has(i) { return this.wins >= WINS[i] }
    left(i) { return Math.max(0, WINS[i] - this.wins) }
    get next() { return WINS.findIndex((_, i) => !this.has(i)) }
    get waiting() { return WINS.map((_, i) => i).filter(i => this.has(i) && !this.seen.has(i)) }

    /** The end of a match, as the game's own Record.Match counts it. Says which trophies that brought. */
    match(won, online, bot) { if (!won || !online || bot) return []; const had = WINS.map((_, i) => this.has(i)); this.wins++; return WINS.map((_, i) => i).filter(i => this.has(i) && !had[i]) }
    /** Only for trying things out here. */
    set(wins) { this.wins = wins; for (const i of [...this.seen]) if (!this.has(i)) this.seen.delete(i) }
    unveil(i) { if (this.has(i)) this.seen.add(i) }
    at(i) { return this.place.indexOf(i) }
    /** Two spots change places. */
    swap(a, b) { if (!this.has(this.place[a])) return false; [this.place[a], this.place[b]] = [this.place[b], this.place[a]]; return true }
  }
  Trophies.WINS = WINS; if (typeof module !== 'undefined') module.exports = Trophies; else self.Trophies = Trophies;
})();
