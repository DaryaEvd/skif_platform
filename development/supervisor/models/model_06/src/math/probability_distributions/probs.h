#pragma once

#include "interval/interval.h"
#include "random_generator/rnd_gen.h"

#include <array>

namespace XRD::math {

// LaTeX: $f(x) = -\lambda e^{-\lambda x}$
double exponential(RandomGenerator &rng, double lambda);
// LaTeX: $f(x) = \dfrac{1}{max - min}$
double uniform(RandomGenerator &rng, double min, double max);
double uniform(RandomGenerator &rng, const Range &range);
/* LaTeX: $f(x) = \dfrac{1}{\sqrt{2 \pi} std} \exp{-\frac{1}{2} \left(\frac{x -
mean}{std}\right)^2}$ */
double normal(RandomGenerator &rng, double mean, double std);
/*
LaTeX:
$f(x) =
    \begin{cases}
        \mathcal{N}(mean, std), & \, x \in [min, max] \\
        0, & \, x \notin [min, max].
    \end{cases}$
*/
double clipped_normal(RandomGenerator &rng, double mean, double std, double min,
                      double max);
/*
LaTeX:
f(x) =
    \begin{equation*}
        \begin{aligned}
            1) &\, k_1 = 1 - 2 \alpha_1, \quad k_2 = 1 - 2 \alpha_2, \\
            2) &\, \textit{Если }k_1^2+k_2^2 \le 1 \textit{, то} \,
\cos{\varphi} = \frac{k_1}{\sqrt{k_1^2 + k_2^2}}, \textit{ и } \sin{\varphi} =
            \frac{k_2}{\sqrt{k_1^2 + k_2^2}}, \\ & \, \textit{иначе повторяется
            шаг 1).}
        \end{aligned}
    \end{equation*}
*/
std::pair<double, double> uniform_cosine_and_sine(RandomGenerator &rng);

} // namespace XRD::math
