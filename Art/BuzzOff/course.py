"""What a course is like before anything is built round it: python3 course.py. Where its areas begin, how steep it is, and its sharpest bends."""
from base import *

if __name__ == '__main__':
    print(f'{LENGTH:.0f} long:', ', '.join(f'{a} {start(a):.1f}' for a in AREAS)); d = np.roll(LINE, -1, 0) - LINE; d /= np.linalg.norm(d, axis=1)[:, None]
    step = LENGTH / len(LINE); k = 4; bend = np.degrees(np.arccos(np.clip((np.roll(d, -k, 0) * d).sum(1), -1, 1))) / (k * step); steep = np.degrees(np.arcsin(d[:, 2]))
    i = int(np.argmax(np.abs(steep))); print(f'steepest {steep[i]:.0f} degrees at {i * step:.0f} {LINE[i].round(1)}')
    while bend.max() > 8.5: i = int(bend.argmax()); print(f'{bend[i]:.1f} degrees a unit at {i * step:.0f} {LINE[i].round(1)}'); bend[np.arange(i - 12, i + 13) % len(bend)] = 0
