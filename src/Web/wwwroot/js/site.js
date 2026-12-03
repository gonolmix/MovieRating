const API_URL = "http://localhost:5010/api";
const PAGE_SIZE = 5;

let usersPage = 1;
let moviesPage = 1;
let reviewsPage = 1;

async function api(method, path, body = null) {
    const options = {
        method,
        headers: {
            "Content-Type": "application/json"
        }
    };

    if (body) {
        options.body = JSON.stringify(body);
    }

    const response = await fetch(API_URL + path, options);

    if (!response.ok) {
        let message = response.statusText;

        try {
            const error = await response.json();
            message = error.detail || error.title || message;
        } catch (e) {
        }

        alert(message);
        throw new Error(message);
    }

    if (response.status === 204) {
        return null;
    }

    return await response.json();
}

function emptyRow(colspan) {
    return `<tr><td colspan="${colspan}" class="text-center">Нет данных</td></tr>`;
}

function actionButtons(entityName, id) {
    return `
        <button type="button" class="btn btn-sm btn-outline-gold me-1" onclick="open${entityName}Modal(${id})">Изменить</button>
        <button type="button" class="btn btn-sm btn-danger" onclick="delete${entityName}(${id})">Удалить</button>
    `;
}

function renderPagination(containerId, currentPage, hasNext, callbackName) {
    const container = document.getElementById(containerId);

    if (!container) {
        return;
    }

    container.innerHTML = `
        <ul class="pagination justify-content-center">
            <li class="page-item ${currentPage === 1 ? "disabled" : ""}">
                <a class="page-link" href="#" onclick="event.preventDefault(); ${callbackName}(${currentPage - 1});">Назад</a>
            </li>
            <li class="page-item active">
                <span class="page-link">${currentPage}</span>
            </li>
            <li class="page-item ${!hasNext ? "disabled" : ""}">
                <a class="page-link" href="#" onclick="event.preventDefault(); ${callbackName}(${currentPage + 1});">Вперёд</a>
            </li>
        </ul>
    `;
}

// ================= USERS =================

window.loadUsers = async function (page = 1) {
    usersPage = page;

    const data = await api("GET", `/users?page=${page}&pageSize=${PAGE_SIZE + 1}`);
    const hasNext = data.length > PAGE_SIZE;
    const items = hasNext ? data.slice(0, PAGE_SIZE) : data;

    const tbody = document.getElementById("usersTableBody");

    tbody.innerHTML = items.length
        ? items.map(user => `
            <tr>
                <td>${user.id}</td>
                <td>${user.username}</td>
                <td>${user.email}</td>
                <td>${actionButtons("User", user.id)}</td>
            </tr>
        `).join("")
        : emptyRow(4);

    renderPagination("usersPagination", usersPage, hasNext, "loadUsers");
};

window.openUserModal = async function (id = null) {
    const form = document.getElementById("userForm");
    form.reset();

    document.getElementById("userId").value = "";

    if (id) {
        const user = await api("GET", `/users/${id}`);

        document.getElementById("userId").value = user.id;
        document.getElementById("userName").value = user.username;
        document.getElementById("userEmail").value = user.email;
        document.getElementById("userModalTitle").textContent = "Редактирование пользователя";
    } else {
        document.getElementById("userModalTitle").textContent = "Новый пользователь";
    }

    const modal = bootstrap.Modal.getOrCreateInstance(document.getElementById("userModal"));
    modal.show();
};

window.deleteUser = async function (id) {
    if (!confirm("Удалить пользователя?")) {
        return;
    }

    await api("DELETE", `/users/${id}`);
    await loadUsers(usersPage);
};

// ================= MOVIES =================

window.loadMovies = async function (page = 1) {
    moviesPage = page;

    const data = await api("GET", `/movies?page=${page}&pageSize=${PAGE_SIZE + 1}`);
    const hasNext = data.length > PAGE_SIZE;
    const items = hasNext ? data.slice(0, PAGE_SIZE) : data;

    const tbody = document.getElementById("moviesTableBody");

    tbody.innerHTML = items.length
        ? items.map(movie => `
            <tr>
                <td>${movie.id}</td>
                <td>${movie.title}</td>
                <td>${movie.releaseYear}</td>
                <td>${movie.directorName}</td>
                <td>${actionButtons("Movie", movie.id)}</td>
            </tr>
        `).join("")
        : emptyRow(5);

    renderPagination("moviesPagination", moviesPage, hasNext, "loadMovies");
};

window.openMovieModal = async function (id = null) {
    const form = document.getElementById("movieForm");
    form.reset();

    document.getElementById("movieId").value = "";

    if (id) {
        const movie = await api("GET", `/movies/${id}`);

        document.getElementById("movieId").value = movie.id;
        document.getElementById("movieTitle").value = movie.title;
        document.getElementById("movieYear").value = movie.releaseYear;
        document.getElementById("movieDirector").value = movie.directorName;
        document.getElementById("movieModalTitle").textContent = "Редактирование фильма";
    } else {
        document.getElementById("movieModalTitle").textContent = "Новый фильм";
    }

    const modal = bootstrap.Modal.getOrCreateInstance(document.getElementById("movieModal"));
    modal.show();
};

window.deleteMovie = async function (id) {
    if (!confirm("Удалить фильм?")) {
        return;
    }

    await api("DELETE", `/movies/${id}`);
    await loadMovies(moviesPage);
};

// ================= REVIEWS =================

window.loadReviews = async function (page = 1) {
    reviewsPage = page;

    const data = await api("GET", `/reviews?page=${page}&pageSize=${PAGE_SIZE + 1}`);
    const hasNext = data.length > PAGE_SIZE;
    const items = hasNext ? data.slice(0, PAGE_SIZE) : data;

    const tbody = document.getElementById("reviewsTableBody");

    tbody.innerHTML = items.length
        ? items.map(review => `
            <tr>
                <td>${review.id}</td>
                <td>${review.movieId}</td>
                <td>${review.userId}</td>
                <td>${review.score}</td>
                <td>${actionButtons("Review", review.id)}</td>
            </tr>
        `).join("")
        : emptyRow(5);

    renderPagination("reviewsPagination", reviewsPage, hasNext, "loadReviews");
};

window.openReviewModal = async function (id = null) {
    const form = document.getElementById("reviewForm");
    form.reset();

    document.getElementById("reviewId").value = "";

    if (id) {
        const review = await api("GET", `/reviews/${id}`);

        document.getElementById("reviewId").value = review.id;
        document.getElementById("reviewMovieId").value = review.movieId;
        document.getElementById("reviewUserId").value = review.userId;
        document.getElementById("reviewScore").value = review.score;
        document.getElementById("reviewComment").value = review.comment;
        document.getElementById("reviewModalTitle").textContent = "Редактирование отзыва";
    } else {
        document.getElementById("reviewModalTitle").textContent = "Новый отзыв";
    }

    const modal = bootstrap.Modal.getOrCreateInstance(document.getElementById("reviewModal"));
    modal.show();
};

window.deleteReview = async function (id) {
    if (!confirm("Удалить отзыв?")) {
        return;
    }

    await api("DELETE", `/reviews/${id}`);
    await loadReviews(reviewsPage);
};

// ================= ANALYTICS =================

window.loadAnalytics = async function () {
    try {
        const topMovies = await api("GET", "/analytics/top-movies?limit=5");
        const topReviewers = await api("GET", "/analytics/top-reviewers?limit=5");
        const monthlyActivity = await api("GET", "/analytics/monthly-activity?limit=6");
        const ratingDistribution = await api("GET", "/analytics/rating-distribution");

        document.getElementById("topMoviesContainer").innerHTML = topMovies.length
            ? topMovies.map(item => `
                <div class="d-flex justify-content-between mb-2">
                    <span>${item.title}</span>
                    <span class="text-gold fw-bold">${Number(item.averageScore || 0).toFixed(1)}</span>
                </div>
            `).join("")
            : "Нет данных";

        document.getElementById("topReviewersContainer").innerHTML = topReviewers.length
            ? topReviewers.map(item => `
                <div class="d-flex justify-content-between mb-2">
                    <span>${item.username}</span>
                    <span class="text-gold fw-bold">${item.reviewsCount}</span>
                </div>
            `).join("")
            : "Нет данных";

        document.getElementById("monthlyActivityContainer").innerHTML = monthlyActivity.length
            ? monthlyActivity.map(item => `
                <div class="d-flex justify-content-between mb-2">
                    <span>${item.month}</span>
                    <span class="text-gold fw-bold">${item.reviewsCount}</span>
                </div>
            `).join("")
            : "Нет данных";

        document.getElementById("ratingDistributionContainer").innerHTML = ratingDistribution.length
            ? ratingDistribution.map(item => `
                <div class="d-flex justify-content-between mb-2">
                    <span>${item.score} баллов</span>
                    <span class="text-gold fw-bold">${item.count}</span>
                </div>
            `).join("")
            : "Нет данных";
    } catch (e) {
        console.error(e);
    }
};

// ================= INIT =================

document.addEventListener("DOMContentLoaded", () => {
    document.getElementById("userForm").addEventListener("submit", async (e) => {
        e.preventDefault();

        const idValue = document.getElementById("userId").value;
        const payload = {
            username: document.getElementById("userName").value,
            email: document.getElementById("userEmail").value
        };

        if (idValue) {
            await api("PUT", `/users/${idValue}`, {
                id: parseInt(idValue, 10),
                ...payload
            });
        } else {
            await api("POST", "/users", payload);
        }

        bootstrap.Modal.getInstance(document.getElementById("userModal")).hide();
        await loadUsers(usersPage);
    });

    document.getElementById("movieForm").addEventListener("submit", async (e) => {
        e.preventDefault();

        const idValue = document.getElementById("movieId").value;
        const payload = {
            title: document.getElementById("movieTitle").value,
            releaseYear: parseInt(document.getElementById("movieYear").value, 10),
            directorName: document.getElementById("movieDirector").value
        };

        if (idValue) {
            await api("PUT", `/movies/${idValue}`, {
                id: parseInt(idValue, 10),
                ...payload
            });
        } else {
            await api("POST", "/movies", payload);
        }

        bootstrap.Modal.getInstance(document.getElementById("movieModal")).hide();
        await loadMovies(moviesPage);
    });

    document.getElementById("reviewForm").addEventListener("submit", async (e) => {
        e.preventDefault();

        const idValue = document.getElementById("reviewId").value;
        const payload = {
            movieId: parseInt(document.getElementById("reviewMovieId").value, 10),
            userId: parseInt(document.getElementById("reviewUserId").value, 10),
            score: parseInt(document.getElementById("reviewScore").value, 10),
            comment: document.getElementById("reviewComment").value
        };

        if (idValue) {
            await api("PUT", `/reviews/${idValue}`, {
                id: parseInt(idValue, 10),
                ...payload
            });
        } else {
            await api("POST", "/reviews", payload);
        }

        bootstrap.Modal.getInstance(document.getElementById("reviewModal")).hide();
        await loadReviews(reviewsPage);
    });

    document.querySelectorAll("#mainTabs button").forEach(button => {
        button.addEventListener("shown.bs.tab", event => {
            if (event.target.getAttribute("data-bs-target") === "#analytics-tab") {
                loadAnalytics();
            }
        });
    });

    loadUsers();
    loadMovies();
    loadReviews();
    loadAnalytics();
});