//! Compute kernels for Automotive.Net behind a C ABI.
//!
//! Every kernel has a managed twin in `NativeKernels.cs`; both must return the same results.
//! Callers own all buffers. Functions return a count, or a negative value when an argument is invalid.

pub const ABI_VERSION: i32 = 1;

#[no_mangle]
pub extern "C" fn amn_abi_version() -> i32 {
    ABI_VERSION
}

/// ASTM E1049 rainflow counting. Writes (range, mean, count) triples and returns how many.
pub fn rainflow(signal: &[f64], out: &mut [f64]) -> i64 {
    let mut stack: Vec<f64> = Vec::with_capacity(64);
    let mut written = 0usize;
    let capacity = out.len() / 3;
    let mut emit = |a: f64, b: f64, count: f64| -> bool {
        if written == capacity {
            return false;
        }
        out[written * 3] = (a - b).abs();
        out[written * 3 + 1] = (a + b) / 2.0;
        out[written * 3 + 2] = count;
        written += 1;
        true
    };

    let mut i = 0;
    while i < signal.len() {
        // Extract the next reversal: skip points that continue in the same direction.
        let x = signal[i];
        i += 1;
        if stack.last() == Some(&x) {
            continue;
        }
        if i < signal.len() && !stack.is_empty() {
            let mut next = i;
            while next < signal.len() && signal[next] == x {
                next += 1;
            }
            if next < signal.len() && (x - stack[stack.len() - 1]) * (signal[next] - x) > 0.0 {
                continue;
            }
        }
        stack.push(x);

        while stack.len() >= 3 {
            let n = stack.len();
            let range = (stack[n - 1] - stack[n - 2]).abs();
            let previous = (stack[n - 2] - stack[n - 3]).abs();
            if range < previous {
                break;
            }
            if n == 3 {
                if !emit(stack[0], stack[1], 0.5) {
                    return -2;
                }
                stack.remove(0);
            } else {
                if !emit(stack[n - 3], stack[n - 2], 1.0) {
                    return -2;
                }
                stack.drain(n - 3..n - 1);
            }
        }
    }
    for pair in stack.windows(2) {
        if !emit(pair[0], pair[1], 0.5) {
            return -2;
        }
    }
    written as i64
}

/// Extracts one signal from `count` classic CAN payloads of 8 bytes.
pub fn can_decode(payloads: &[u8], out: &mut [f64], start: u32, length: u32, big_endian: bool, signed: bool, factor: f64, offset: f64) {
    let mask = if length == 64 { u64::MAX } else { (1u64 << length) - 1 };
    // DBC numbers a big-endian signal by its most significant bit.
    let shift = if big_endian {
        let msb = (7 - start / 8) * 8 + start % 8;
        msb + 1 - length
    } else {
        start
    };
    for (chunk, value) in payloads.chunks_exact(8).zip(out.iter_mut()) {
        let bytes: [u8; 8] = chunk.try_into().unwrap();
        let word = if big_endian { u64::from_be_bytes(bytes) } else { u64::from_le_bytes(bytes) };
        let raw = (word >> shift) & mask;
        let number = if signed && length < 64 && raw >> (length - 1) == 1 {
            (raw | !mask) as i64 as f64
        } else if signed {
            raw as i64 as f64
        } else {
            raw as f64
        };
        *value = number * factor + offset;
    }
}

/// Largest-triangle-three-buckets downsampling. Writes the selected indices.
pub fn lttb(x: &[f64], y: &[f64], out: &mut [i32]) -> i64 {
    let n = x.len();
    let m = out.len();
    if m >= n {
        for (i, o) in out.iter_mut().take(n).enumerate() {
            *o = i as i32;
        }
        return n as i64;
    }
    let every = (n - 2) as f64 / (m - 2) as f64;
    let mut a = 0usize;
    out[0] = 0;
    for i in 0..m - 2 {
        let next_start = ((i + 1) as f64 * every) as usize + 1;
        let next_end = (((i + 2) as f64 * every) as usize + 1).min(n);
        let len = (next_end - next_start) as f64;
        let (mut ax, mut ay) = (0.0, 0.0);
        for j in next_start..next_end {
            ax += x[j];
            ay += y[j];
        }
        ax /= len;
        ay /= len;
        let start = (i as f64 * every) as usize + 1;
        let (mut best, mut chosen) = (-1.0, start);
        for j in start..next_start {
            let area = ((x[a] - ax) * (y[j] - y[a]) - (x[a] - x[j]) * (ay - y[a])).abs();
            if area > best {
                best = area;
                chosen = j;
            }
        }
        out[i + 1] = chosen as i32;
        a = chosen;
    }
    out[m - 1] = (n - 1) as i32;
    m as i64
}

/// # Safety
/// `signal` must hold `n` values and `out` must hold `capacity * 3` values.
#[no_mangle]
pub unsafe extern "C" fn amn_rainflow(signal: *const f64, n: usize, out: *mut f64, capacity: usize) -> i64 {
    if signal.is_null() || out.is_null() {
        return -1;
    }
    rainflow(std::slice::from_raw_parts(signal, n), std::slice::from_raw_parts_mut(out, capacity * 3))
}

/// # Safety
/// `payloads` must hold `count * 8` bytes and `out` must hold `count` values.
#[no_mangle]
pub unsafe extern "C" fn amn_can_decode(payloads: *const u8, count: usize, out: *mut f64, start: u32, length: u32, big_endian: i32, signed: i32, factor: f64, offset: f64) -> i64 {
    let fits = if big_endian != 0 { start < 64 && length <= (7 - start / 8) * 8 + start % 8 + 1 } else { start < 64 && start + length <= 64 };
    if payloads.is_null() || out.is_null() || length == 0 || !fits {
        return -1;
    }
    can_decode(std::slice::from_raw_parts(payloads, count * 8), std::slice::from_raw_parts_mut(out, count), start, length, big_endian != 0, signed != 0, factor, offset);
    count as i64
}

/// # Safety
/// `x` and `y` must hold `n` values and `out` must hold `m` indices.
#[no_mangle]
pub unsafe extern "C" fn amn_lttb(x: *const f64, y: *const f64, n: usize, out: *mut i32, m: usize) -> i64 {
    if x.is_null() || y.is_null() || out.is_null() || m < 3 {
        return -1;
    }
    lttb(std::slice::from_raw_parts(x, n), std::slice::from_raw_parts(y, n), std::slice::from_raw_parts_mut(out, m))
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn rainflow_matches_astm_e1049_example() {
        let mut out = [0.0; 30];
        let n = rainflow(&[-2.0, 1.0, -3.0, 5.0, -1.0, 3.0, -4.0, 4.0, -2.0], &mut out) as usize;
        let mut cycles: Vec<(i32, f64)> = (0..n).map(|i| (out[i * 3] as i32, out[i * 3 + 2])).collect();
        cycles.sort_by(|a, b| a.partial_cmp(b).unwrap());
        assert_eq!(cycles, vec![(3, 0.5), (4, 0.5), (4, 1.0), (6, 0.5), (8, 0.5), (8, 0.5), (9, 0.5)]);
    }

    #[test]
    fn decodes_both_byte_orders() {
        let mut out = [0.0];
        can_decode(&[0x34, 0x12, 0, 0, 0, 0, 0, 0], &mut out, 0, 16, false, false, 1.0, 0.0);
        assert_eq!(out[0], 0x1234 as f64);
        can_decode(&[0x12, 0x34, 0, 0, 0, 0, 0, 0], &mut out, 7, 16, true, false, 1.0, 0.0);
        assert_eq!(out[0], 0x1234 as f64);
        can_decode(&[0xFF, 0xFF, 0, 0, 0, 0, 0, 0], &mut out, 0, 16, false, true, 0.5, 1.0);
        assert_eq!(out[0], 0.5);
    }
}
