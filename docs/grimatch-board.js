(() => {
  "use strict";

  const width = 6;
  const height = 5;
  const cellCount = width * height;
  const categories = Object.freeze(["sword", "shield", "magic", "food", "gold"]);
  const generationLimit = 512;
  const activationLimit = 32;

  const columnOf = (index) => index % width;
  const rowOf = (index) => Math.floor(index / width);
  const indexOf = (column, row) => row * width + column;
  const contains = (index) => Number.isInteger(index) && index >= 0 && index < cellCount;
  const pick = (options, random) => options[Math.floor(random() * options.length)];

  function adjacent(first, second) {
    return contains(first) && contains(second)
      && Math.abs(columnOf(first) - columnOf(second)) + Math.abs(rowOf(first) - rowOf(second)) === 1;
  }

  function swap(board, first, second) {
    if (!adjacent(first, second)) {
      throw new RangeError("Only adjacent tiles can be swapped.");
    }
    [board[first], board[second]] = [board[second], board[first]];
  }

  function findMatches(board) {
    const matches = [];

    function scanLine(start, stride, length, orientation) {
      let offset = 0;
      while (offset < length) {
        const index = start + offset * stride;
        const category = board[index]?.category;
        let end = offset + 1;
        if (category) {
          while (end < length && board[start + end * stride]?.category === category) {
            end++;
          }
          const size = end - offset;
          if (size >= 3) {
            const positions = Array.from({ length: size }, (_, step) => index + step * stride);
            matches.push({ category, orientation, positions, size });
          }
        }
        offset = end;
      }
    }

    // Preserve Unity's bottom-up match order for simultaneous effects and special placement.
    for (let row = height - 1; row >= 0; row--) {
      scanLine(indexOf(0, row), 1, width, "row");
    }
    for (let column = 0; column < width; column++) {
      scanLine(indexOf(column, height - 1), -width, height, "column");
    }
    return matches;
  }

  function validMove(board) {
    for (let first = 0; first < cellCount; first++) {
      const category = board[first]?.category;
      if (!category) continue;

      const neighbors = [];
      if (columnOf(first) < width - 1) neighbors.push(first + 1);
      if (rowOf(first) < height - 1) neighbors.push(first + width);

      for (const second of neighbors) {
        const neighbor = board[second]?.category;
        if (!neighbor || neighbor === category) continue;
        swap(board, first, second);
        const createsMatch = findMatches(board).length > 0;
        swap(board, first, second);
        if (createsMatch) return [first, second];
      }
    }
    return null;
  }

  function generate(random = Math.random) {
    for (let attempt = 0; attempt < generationLimit; attempt++) {
      const board = Array(cellCount);
      for (let row = height - 1; row >= 0; row--) {
        for (let column = 0; column < width; column++) {
          const index = indexOf(column, row);
          const allowed = categories.filter((category) => {
            const horizontal = column >= 2
              && board[index - 1].category === category && board[index - 2].category === category;
            const vertical = row <= height - 3
              && board[index + width].category === category && board[index + width * 2].category === category;
            return !horizontal && !vertical;
          });
          board[index] = { category: pick(allowed, random) };
        }
      }
      if (validMove(board)) return board;
    }
    throw new Error("Unable to generate a playable board.");
  }

  function specialForMatch(match, arcaneChance, random) {
    if (match.category === "food" && match.size === 4) return "lantern";
    if (match.size >= 6 || (match.category === "magic" && match.size === 5)) return "lightning";
    if (match.size === 5) return "bomb";
    if (match.category === "magic" && arcaneChance > 0 && random() < arcaneChance) return "lightning";
    return null;
  }

  function targetPositions(board, pattern, position, direction = "row") {
    if (!contains(position) || !board[position]) return [];
    const row = rowOf(position);
    const column = columnOf(position);
    if (pattern === "line") {
      return direction === "column"
        ? Array.from({ length: height }, (_, y) => indexOf(column, y))
        : Array.from({ length: width }, (_, x) => indexOf(x, row));
    }
    if (pattern === "kind") {
      const category = board[position].category;
      return board.flatMap((tile, index) => tile?.category === category ? [index] : []);
    }
    if (pattern === "square") {
      const positions = [];
      for (let y = Math.max(0, row - 1); y <= Math.min(height - 1, row + 1); y++) {
        for (let x = Math.max(0, column - 1); x <= Math.min(width - 1, column + 1); x++) {
          positions.push(indexOf(x, y));
        }
      }
      return positions;
    }
    return [];
  }

  function resolve(board, matches, first, second, { random = Math.random, arcaneChance = 0 } = {}) {
    const protectedPositions = new Set();
    const created = [];
    for (const match of matches) {
      const special = specialForMatch(match, arcaneChance, random);
      if (!special) continue;

      const middle = match.positions[Math.floor(match.size / 2)];
      const candidates = [second, first, middle, ...match.positions];
      const position = candidates.find((candidate) => match.positions.includes(candidate)
        && !protectedPositions.has(candidate) && !board[candidate].special);
      if (position === undefined) continue;

      const direction = special === "lightning" ? match.orientation : undefined;
      board[position] = { category: match.category, special, direction };
      protectedPositions.add(position);
      created.push({ position, special, direction });
    }

    return { ...resolveClear(board, matches.flatMap(match => match.positions), protectedPositions), created };
  }

  function resolveClear(board, targets, protectedPositions = new Set()) {
    const positions = new Set();
    const queue = [];
    function mark(position) {
      if (protectedPositions.has(position) || positions.has(position)) return;
      positions.add(position);
      if (board[position]?.special) queue.push(position);
    }

    for (const position of targets) mark(position);

    const activations = [];
    let lanterns = 0;
    while (activations.length < queue.length && activations.length < activationLimit) {
      const position = queue[activations.length];
      const { special, direction } = board[position];
      activations.push({ position, special, direction });
      if (special === "bomb") {
        for (const target of targetPositions(board, "square", position)) mark(target);
      } else if (special === "lightning") {
        for (const target of targetPositions(board, "line", position, direction)) mark(target);
      } else if (special === "lantern") {
        lanterns++;
      }
    }

    return { positions, created: [], activations, lanterns, safetyLimitReached: activations.length < queue.length };
  }

  function refill(board, positions, random = Math.random) {
    for (const position of positions) board[position] = null;
    for (let column = 0; column < width; column++) {
      let landingRow = height - 1;
      for (let row = height - 1; row >= 0; row--) {
        const tile = board[indexOf(column, row)];
        if (!tile) continue;
        board[indexOf(column, landingRow--)] = tile;
      }
      while (landingRow >= 0) {
        board[indexOf(column, landingRow--)] = { category: pick(categories, random) };
      }
    }
  }

  function curse(board, count, random = Math.random) {
    const candidates = [];
    board.forEach((tile, index) => {
      if (tile && !tile.special && !tile.cursed) candidates.push(index);
    });
    for (let index = candidates.length - 1; index > 0; index--) {
      const target = Math.floor(random() * (index + 1));
      [candidates[index], candidates[target]] = [candidates[target], candidates[index]];
    }
    const cursed = candidates.slice(0, Math.max(0, count));
    for (const position of cursed) board[position].cursed = true;
    return cursed;
  }

  globalThis.GrimatchBoard = Object.freeze({
    width, height, categories, generate, findMatches, adjacent, swap, validMove, targetPositions, resolve, resolveClear, refill, curse
  });
})();
